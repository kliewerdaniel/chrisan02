import { Injectable } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class AudioService {
  private queue: string[] = [];
  private isPlaying = false;
  private currentAudio: HTMLAudioElement | null = null;

  play(url: string): void {
    this.queue.push(url);
    this.processQueue();
  }

  private processQueue(): void {
    if (this.isPlaying || this.queue.length === 0) return;

    this.isPlaying = true;
    const url = this.queue.shift()!;

    this.currentAudio = new Audio(url);
    this.currentAudio.onended = () => {
      this.isPlaying = false;
      this.currentAudio = null;
      setTimeout(() => this.processQueue(), 100);
    };
    this.currentAudio.onerror = () => {
      this.isPlaying = false;
      this.currentAudio = null;
      setTimeout(() => this.processQueue(), 100);
    };

    this.currentAudio.play().catch(() => {
      this.isPlaying = false;
      this.currentAudio = null;
      setTimeout(() => this.processQueue(), 100);
    });
  }

  stop(): void {
    if (this.currentAudio) {
      this.currentAudio.pause();
      this.currentAudio = null;
    }
    this.queue = [];
    this.isPlaying = false;
  }

  replay(url: string): void {
    this.stop();
    this.play(url);
  }
}
