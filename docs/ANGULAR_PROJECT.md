# Angular 18+ Project Specification

Complete setup and component specifications for the frontend application.

## Project Creation

```bash
ng new chris-companion --standalone --style=scss --ssr=false
cd chris-companion
```

## Required NPM Packages

```bash
npm install @angular/cdk @angular/material
```

## Project Structure

```
chris-companion/
├── src/app/
│   ├── components/
│   │   ├── header/
│   │   ├── chat/
│   │   ├── message/
│   │   ├── typing-indicator/
│   │   ├── input-area/
│   │   ├── memory-panel/
│   │   ├── persona-panel/
│   │   ├── reset-modal/
│   │   └── toast/
│   ├── services/
│   │   ├── chat.service.ts
│   │   ├── memory.service.ts
│   │   ├── persona.service.ts
│   │   ├── audio.service.ts
│   │   └── auto-mode.service.ts
│   ├── models/
│   ├── environments/
│   ├── app.component.ts
│   ├── app.component.scss
│   └── app.config.ts
```

---

## Standalone Components

All components are standalone. No NgModules.

| Component | Responsibilities |
|-----------|------------------|
| **AppComponent** | Root layout, global state, toast container |
| **HeaderComponent** | Logo, status indicator dot, speed dial menu, memory / persona / export / reset / auto mode buttons |
| **ChatComponent** | Scrollable message list, welcome state, scroll-to-bottom button, automatic scroll management |
| **MessageComponent** | Single message bubble, copy button, timestamp, audio replay button |
| **TypingIndicatorComponent** | Animated three dot indicator while waiting for response |
| **InputAreaComponent** | Auto-resizing textarea, send button, context bar, character counter |
| **MemoryPanelComponent** | Slide-over panel, memory list, inline edit, delete, add new memory |
| **PersonaPanelComponent** | Slide-over panel, JSON textarea editor, save / cancel buttons |
| **ResetModalComponent** | Confirmation modal with three options: Reset conversation, Clear memories, Reset everything |
| **ToastComponent** | Toast notification system for success / error messages |

---

## Angular Services

### AudioService
✅ Queue-based sequential audio playback
✅ One audio plays at a time
✅ Next audio in queue starts automatically when current ends
✅ No overlapping audio
✅ Play, pause, stop, clear queue methods
✅ Replay individual messages on demand

### AutoModeService
✅ Polls `/auto-mode/poll` every 4 seconds using `setInterval`
✅ Pauses polling for 5 seconds after user types anything
✅ Stops cleanly when auto mode is disabled
✅ Automatically plays audio when proactive message arrives
✅ Adds message to chat history automatically

### ChatService
✅ Handles all `/chat` API calls
✅ Manages message history state
✅ Tracks loading state
✅ Emits new messages via Observable

### MemoryService
✅ CRUD operations for memories
✅ Caches memory state
✅ Optimistic updates

### PersonaService
✅ Load and update persona configuration
✅ JSON validation

---

## Environment Configuration

`src/environments/environment.ts`:
```typescript
export const environment = {
  production: false,
  apiUrl: 'http://localhost:5000'
};
```

`src/environments/environment.prod.ts`:
```typescript
export const environment = {
  production: true,
  apiUrl: ''
};
```

---

## AudioService Implementation

```typescript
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
}
```

✅ Exact same behavior as original index.html JavaScript implementation

---

## AutoModeService Implementation

```typescript
@Injectable({ providedIn: 'root' })
export class AutoModeService {
  private enabled = false;
  private pollInterval: any = null;
  private userActivityTime = 0;

  enable(): void {
    this.enabled = true;
    this.userActivityTime = Date.now();
    this.startPolling();
  }

  disable(): void {
    this.enabled = false;
    this.stopPolling();
  }

  notifyUserActivity(): void {
    this.userActivityTime = Date.now();
  }

  private startPolling(): void {
    this.pollInterval = setInterval(async () => {
      if (Date.now() - this.userActivityTime < 5000) return;

      try {
        const response = await fetch(`${environment.apiUrl}/auto-mode/poll`);
        const data = await response.json();

        if (data.message) {
          // Add message to chat history
          // Play audio automatically
        }
      } catch (e) {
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
```

---

## Production Deployment

Build Angular application and output to .NET wwwroot folder:

```bash
ng build --configuration production --output-path ../ChrisCompanion/wwwroot
```

✅ All static files served directly from ASP.NET Core
✅ No separate web server required
✅ No CORS configuration needed in production

---

## Critical Implementation Notes

✅ No state management libraries (NgRx, etc) - use simple services with Observables
✅ Mobile first responsive design
✅ Perfect scroll behavior (stay at bottom unless user scrolls up)
✅ No page reloads ever
✅ All API calls have proper error handling
✅ Retry logic for failed requests
✅ Loading states for all operations
✅ Same exact UI behavior as original implementation
✅ Same exact interaction patterns
✅ No UI changes, no improvements, no redesigns