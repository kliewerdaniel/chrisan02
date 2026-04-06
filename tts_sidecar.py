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
    global OUTPUT_DIR, REFERENCE_AUDIO
    
    # Set root path from command line argument if provided
    if len(sys.argv) > 1:
        root = Path(sys.argv[1])
        OUTPUT_DIR = root / "audio_outputs"
        REFERENCE_AUDIO = root / "chris.wav"
    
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
