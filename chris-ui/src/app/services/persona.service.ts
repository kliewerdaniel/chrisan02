import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';
import { Persona } from '../models/models';

@Injectable({ providedIn: 'root' })
export class PersonaService {
  private persona: Persona | null = null;

  constructor(private http: HttpClient) {}

  async loadPersona(): Promise<Persona> {
    try {
      this.persona = await this.httpGet<Persona>(`${environment.apiUrl}/persona`);
    } catch {
      this.persona = this.getDefaultPersona();
    }
    return this.persona;
  }

  async updatePersona(persona: Persona): Promise<void> {
    await this.httpPut(`${environment.apiUrl}/persona`, { persona });
    this.persona = persona;
  }

  getPersona(): Persona | null {
    return this.persona;
  }

  private getDefaultPersona(): Persona {
    return {
      name: 'Chris',
      personality_traits: ['warm', 'thoughtful', 'calm'],
      background: 'A close friend who listens deeply.',
      speaking_rules: ['Keep responses conversational', 'Ask follow-up questions naturally'],
      example_phrases: ['That makes sense', 'Tell me more about that']
    };
  }

  private httpGet<T>(url: string): Promise<T> {
    return new Promise((resolve, reject) => {
      this.http.get<T>(url).subscribe({ next: resolve, error: reject });
    });
  }

  private httpPut(url: string, body: any): Promise<any> {
    return new Promise((resolve, reject) => {
      this.http.put(url, body).subscribe({ next: resolve, error: reject });
    });
  }
}
