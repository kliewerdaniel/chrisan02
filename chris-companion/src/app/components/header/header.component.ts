import { Component, EventEmitter, Output, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [CommonModule, MatButtonModule, MatIconModule, MatMenuModule],
  templateUrl: './header.component.html',
  styleUrls: ['./header.component.scss']
})
export class HeaderComponent {
  @Input() autoModeEnabled = false;
  @Output() toggleAutoMode = new EventEmitter<boolean>();
  @Output() openMemoryPanel = new EventEmitter<void>();
  @Output() openPersonaPanel = new EventEmitter<void>();
  @Output() openResetModal = new EventEmitter<void>();
  @Output() exportConversation = new EventEmitter<void>();
  @Output() resetConversation = new EventEmitter<void>();
}
