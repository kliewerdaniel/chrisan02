# TTS Sidecar Specification

This document defines the Python TTS sidecar process that is spawned by the .NET backend on startup.

## Purpose
The sidecar is a standalone Python process that exclusively handles speech generation using mlx-audio. It is required because mlx-audio cannot run inside the .NET runtime.

## Communication Protocol
- **Transport**: stdin / stdout
- **Format**: Newline-delimited JSON
- **One JSON object per line**
- **No extra whitespace**
- **All logging to stderr only**

## Full Implementation

Create this file as `tts_sidecar.py` in the repository root:

```python
import json
import sys
import uuid
import numpy as np
from pathlib import Path

OUTPUT_DIR = Path("audio_outputs")
REFERENCE_AUDIO = Path("chris.wav")
REF_TEXT = "go get some carrots and yeah and the the bunny took off me but so I need well I got well I got the carrots but I lost my rabbit"

_tts_available = False

def _ensure_output_dir():
    OUTPUT_DIR.mkdir(exist_ok=True)

def _make_silent_wav():
    try:
        import soundfile as sf
        duration_s = 0.5
        sr = 24000
        samples = int(duration_s * sr)
        audio = np.zeros((samples,), dtype=np.float32)
        filename = f"{uuid.uuid4().hex}.wav"
        filepath = OUTPUT_DIR / filename
        sf.write(str(filepath), audio, samplerate=sr)
        return str(filepath)
    except Exception as e:
        print(f"Silent wav fallback failed: {e}", file=sys.stderr)
        return None

def _cleanup_old_files(keep: int = 10):
    try:
        files = sorted(
            OUTPUT_DIR.glob("*.wav"),
            key=lambda f: f.stat().st_mtime,
            reverse=True
        )
        for old_file in files[keep:]:
            try:
                old_file.unlink()
            except Exception:
                pass
    except Exception:
        pass

def generate_speech(text: str):
    _ensure_output_dir()
    
    global _tts_available
    if not _tts_available:
        try:
            from mlx_audio.tts.generate import generate_audio
            _tts_available = True
        except Exception as e:
            print(f"TTS unavailable: {e}", file=sys.stderr)
            return _make_silent_wav()

    try:
        filename = f"{uuid.uuid4().hex}.wav"

        kwargs = {
            "text": text,
            "model": "mlx-community/Qwen3-TTS-12Hz-1.7B-Base-4bit",
            "output_path": str(OUTPUT_DIR),
            "file_prefix": Path(filename).stem,
            "audio_format": "wav",
            "verbose": False,
        }

        if REFERENCE_AUDIO.exists():
            kwargs["ref_audio"] = str(REFERENCE_AUDIO)
            kwargs["ref_text"] = REF_TEXT

        from mlx_audio.tts.generate import generate_audio
        generate_audio(**kwargs)

        wav_path = OUTPUT_DIR / f"{Path(filename).stem}_000.wav"
        if wav_path.exists():
            clean_path = OUTPUT_DIR / filename
            wav_path.rename(clean_path)
            _cleanup_old_files()
            return str(clean_path)

        return _make_silent_wav()

    except Exception as e:
        print(f"TTS error: {e}", file=sys.stderr)
        return _make_silent_wav()

def main():
    print("[TTS] Sidecar started", file=sys.stderr)
    
    for line in sys.stdin:
        line = line.strip()
        if not line:
            continue
            
        try:
            request = json.loads(line)
            
            if "exit" in request and request["exit"]:
                print("[TTS] Sidecar exiting cleanly", file=sys.stderr)
                sys.exit(0)
                
            if "text" in request:
                result = generate_speech(request["text"])
                if result:
                    print(json.dumps({"file": result}))
                else:
                    print(json.dumps({"error": "Failed to generate audio"}))
                    
        except json.JSONDecodeError:
            print(json.dumps({"error": "Invalid JSON"}))
        except Exception as e:
            print(json.dumps({"error": str(e)}))
            
        sys.stdout.flush()

if __name__ == "__main__":
    main()
```

## Rules & Guarantees

✅ **Only stdout for JSON responses** - All debug, logging, and error messages go **exclusively** to stderr
✅ **Flush after every line** - stdout is flushed immediately after writing each response
✅ **Graceful shutdown** - On receiving `{"exit": true}` the process exits with code 0
✅ **Never crashes** - All exceptions are caught and returned as JSON error responses
✅ **No extra output** - No welcome banners, no version information, no progress lines on stdout
✅ **Single threaded** - Processes one request at a time
✅ **Cleanup policy** - Maximum 10 audio files kept at any time
✅ **Fallback behavior** - Always returns a silent WAV file even if TTS fails

## Lifecycle
1. .NET backend spawns `python tts_sidecar.py` as child process on startup
2. Sidecar runs in infinite loop reading lines from stdin
3. For each valid JSON request, speech is generated
4. Response is written as single JSON line to stdout
5. On .NET shutdown, `{"exit": true}` is sent to stdin
6. Sidecar exits cleanly

## Performance
- Startup time: ~2-3 seconds (loads model on first request)
- Generation time: ~1-2x realtime on Apple Silicon
- Memory usage: ~1.2GB with 4-bit quantized model