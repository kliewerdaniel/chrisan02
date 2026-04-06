import { Component, OnInit, OnDestroy } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { HeaderComponent } from './components/header/header.component';
import { ChatComponent } from './components/chat/chat.component';
import { InputAreaComponent } from './components/input-area/input-area.component';
import { ToastComponent } from './components/toast/toast.component';
import { MemoryPanelComponent } from './components/memory-panel/memory-panel.component';
import { PersonaPanelComponent } from './components/persona-panel/persona-panel.component';
import { ResetModalComponent } from './components/reset-modal/reset-modal.component';
import { ChatService } from './services/chat.service';
import { AudioService } from './services/audio.service';
import { AutoModeService } from './services/auto-mode.service';
import { MemoryService } from './services/memory.service';
import { PersonaService } from './services/persona.service';
import { Message, AutoModePollResponse } from './models/models';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, HeaderComponent, ChatComponent, InputAreaComponent, ToastComponent, MemoryPanelComponent, PersonaPanelComponent, ResetModalComponent],
  templateUrl: './app.component.html',
  styleUrls: ['./app.component.scss']
})
export class AppComponent implements OnInit, OnDestroy {
  showMemoryPanel = false;
  showPersonaPanel = false;
  showResetModal = false;
  autoModeEnabled = false;

  constructor(
    public chatService: ChatService,
    public audioService: AudioService,
    public autoModeService: AutoModeService,
    public memoryService: MemoryService,
    public personaService: PersonaService
  ) {}

  ngOnInit(): void {
    this.autoModeService.onMessage = (data: AutoModePollResponse) => {
      if (data.message) {
        const msg: Message = {
          id: Date.now(),
          role: 'assistant',
          content: data.message,
          timestamp: Date.now() / 1000,
          session_id: 'default'
        };
        this.chatService.addMessage(msg);
        if (data.audio_url) {
          this.audioService.play(data.audio_url);
        }
      }
    };
  }

  ngOnDestroy(): void {
    this.autoModeService.disable();
  }

  onSendMessage(message: string): void {
    this.chatService.sendMessage(message).then(response => {
      if (response.audio_url) {
        this.audioService.play(response.audio_url);
      }
    });
  }

  async onToggleAutoMode(enabled: boolean): Promise<void> {
    this.autoModeEnabled = enabled;
    if (enabled) {
      await this.autoModeService.enable();
    } else {
      await this.autoModeService.disable();
    }
  }

  onUserActivity(): void {
    this.autoModeService.notifyUserActivity();
  }

  onExportConversation(): void {
    window.open(`${(window as any).environment?.apiUrl || 'http://localhost:5000'}/export`, '_blank');
  }

  onResetConversation(): void {
    this.chatService.clearMessages();
    fetch('http://localhost:5000/reset', { method: 'DELETE' });
  }

  onHandleReset(type: string): void {
    if (type === 'conversation' || type === 'everything') {
      this.onResetConversation();
    }
    if (type === 'memories' || type === 'everything') {
      this.memoryService.clearMemories();
    }
  }
}
