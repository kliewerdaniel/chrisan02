import { Component, EventEmitter, Output, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MemoryService } from '../../services/memory.service';

@Component({
  selector: 'app-memory-panel',
  standalone: true,
  imports: [CommonModule, FormsModule, MatButtonModule, MatIconModule, MatInputModule],
  templateUrl: './memory-panel.component.html',
  styleUrls: ['./memory-panel.component.scss']
})
export class MemoryPanelComponent implements OnInit {
  @Output() close = new EventEmitter<void>();
  memories: { key: string, value: string }[] = [];
  newKey = '';
  newValue = '';

  constructor(private memoryService: MemoryService) {}

  async ngOnInit(): Promise<void> {
    const data = await this.memoryService.loadMemories();
    this.memories = Object.entries(data).map(([key, value]) => ({ key, value }));
  }

  async onSave(): Promise<void> {
    const obj: Record<string, string> = {};
    this.memories.forEach(m => { obj[m.key] = m.value; });
    await this.memoryService.updateMemories(obj);
  }

  onAdd(): void {
    if (this.newKey.trim()) {
      this.memories.push({ key: this.newKey.trim(), value: this.newValue.trim() });
      this.newKey = '';
      this.newValue = '';
      this.onSave();
    }
  }

  onDelete(index: number): void {
    this.memories.splice(index, 1);
    this.onSave();
  }
}
