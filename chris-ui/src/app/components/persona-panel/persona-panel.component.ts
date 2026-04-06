import { Component, EventEmitter, Output, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { PersonaService } from '../../services/persona.service';
import { Persona } from '../../models/models';

@Component({
  selector: 'app-persona-panel',
  standalone: true,
  imports: [CommonModule, FormsModule, MatButtonModule, MatIconModule],
  templateUrl: './persona-panel.component.html',
  styleUrls: ['./persona-panel.component.scss']
})
export class PersonaPanelComponent implements OnInit {
  @Output() close = new EventEmitter<void>();
  personaJson = '';

  constructor(private personaService: PersonaService) {}

  async ngOnInit(): Promise<void> {
    const persona = await this.personaService.loadPersona();
    this.personaJson = JSON.stringify(persona, null, 2);
  }

  async onSave(): Promise<void> {
    try {
      const persona = JSON.parse(this.personaJson) as Persona;
      await this.personaService.updatePersona(persona);
      this.close.emit();
    } catch {
      // Invalid JSON
    }
  }
}
