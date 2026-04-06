import { Component, EventEmitter, Output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';

@Component({
  selector: 'app-reset-modal',
  standalone: true,
  imports: [CommonModule, MatButtonModule],
  templateUrl: './reset-modal.component.html',
  styleUrls: ['./reset-modal.component.scss']
})
export class ResetModalComponent {
  @Output() close = new EventEmitter<void>();
  @Output() reset = new EventEmitter<string>();

  onReset(type: string): void {
    this.reset.emit(type);
    this.close.emit();
  }
}
