import { Component, EventEmitter, Output, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';

@Component({
  selector: 'app-input-area',
  standalone: true,
  imports: [CommonModule, FormsModule, MatButtonModule, MatIconModule],
  templateUrl: './input-area.component.html',
  styleUrls: ['./input-area.component.scss']
})
export class InputAreaComponent {
  @Output() sendMessage = new EventEmitter<string>();
  @Output() userActivity = new EventEmitter<void>();
  @Input() disabled = false;
  message = '';

  onSend(): void {
    const text = this.message.trim();
    if (!text || this.disabled) return;
    this.sendMessage.emit(text);
    this.message = '';
    this.userActivity.emit();
  }

  onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      this.onSend();
    }
  }

  onInput(): void {
    this.userActivity.emit();
  }
}
