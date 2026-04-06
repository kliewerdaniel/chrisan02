import { Component, Input, AfterViewChecked, OnChanges, SimpleChanges, ViewChild, ElementRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MessageComponent } from '../message/message.component';
import { TypingIndicatorComponent } from '../typing-indicator/typing-indicator.component';
import { Message } from '../../models/models';

@Component({
  selector: 'app-chat',
  standalone: true,
  imports: [CommonModule, MessageComponent, TypingIndicatorComponent],
  templateUrl: './chat.component.html',
  styleUrls: ['./chat.component.scss']
})
export class ChatComponent implements AfterViewChecked, OnChanges {
  @Input() messages: Message[] | null = null;
  @Input() loading = false;
  @ViewChild('scrollContainer') private scrollContainer!: ElementRef;
  private shouldScroll = true;
  private previousMessageCount = 0;

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['messages']) {
      const current = this.messages?.length ?? 0;
      if (current !== this.previousMessageCount) {
        this.previousMessageCount = current;
        // Only auto-scroll if already near bottom or this is initial load
        if (this.isNearBottom() || current <= 1) {
          this.shouldScroll = true;
        }
      }
    }

    if (changes['loading'] && !this.loading && this.isNearBottom()) {
      this.shouldScroll = true;
    }
  }

  ngAfterViewChecked(): void {
    if (this.shouldScroll && this.scrollContainer) {
      this.scrollToBottom();
      this.shouldScroll = false;
    }
  }

  private isNearBottom(): boolean {
    if (!this.scrollContainer) return true;
    const el = this.scrollContainer.nativeElement;
    return el.scrollHeight - el.scrollTop - el.clientHeight < 100;
  }

  onScroll(): void {
    // User manually scrolled; only re-enable auto-scroll if they go back to bottom
    this.shouldScroll = this.isNearBottom();
  }

  scrollToBottom(): void {
    const el = this.scrollContainer.nativeElement;
    el.scrollTop = el.scrollHeight;
  }
}