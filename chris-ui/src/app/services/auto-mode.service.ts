import { Injectable } from '@angular/core';
import { environment } from '../../environments/environment';
import { AutoModePollResponse } from '../models/models';

@Injectable({ providedIn: 'root' })
export class AutoModeService {
  private enabled = false;
  private pollInterval: any = null;
  private userActivityTime = 0;
  onMessage?: (data: AutoModePollResponse) => void;

  async enable(): Promise<void> {
    this.enabled = true;
    this.userActivityTime = Date.now();
    await fetch(`${environment.apiUrl}/auto-mode`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ enabled: true })
    });
    this.startPolling();
  }

  async disable(): Promise<void> {
    this.enabled = false;
    this.stopPolling();
    await fetch(`${environment.apiUrl}/auto-mode`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ enabled: false })
    }).catch(() => {});
  }

  notifyUserActivity(): void {
    this.userActivityTime = Date.now();
  }

  isEnabled(): boolean {
    return this.enabled;
  }

  private startPolling(): void {
    this.pollInterval = setInterval(async () => {
      if (!this.enabled) return;
      if (Date.now() - this.userActivityTime < 5000) return;

      try {
        const response = await fetch(`${environment.apiUrl}/auto-mode/poll`);
        const data = await response.json();

        if (data.message && this.onMessage) {
          this.onMessage(data);
        }
      } catch {
        // Silent fail
      }
    }, 4000);
  }

  private stopPolling(): void {
    if (this.pollInterval) {
      clearInterval(this.pollInterval);
      this.pollInterval = null;
    }
  }
}
