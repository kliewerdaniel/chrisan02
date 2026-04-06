import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { ChatResponse, Message } from '../models/models';

@Injectable({ providedIn: 'root' })
export class ChatService {
  private messagesSubject = new BehaviorSubject<Message[]>([]);
  messages$ = this.messagesSubject.asObservable();
  loading = false;

  constructor(private http: HttpClient) {}

  async sendMessage(message: string): Promise<ChatResponse> {
    this.loading = true;
    const userMsg: Message = {
      id: Date.now(),
      role: 'user',
      content: message,
      timestamp: Date.now() / 1000,
      session_id: 'default'
    };
    const current = this.messagesSubject.value;
    this.messagesSubject.next([...current, userMsg]);

    try {
      const response = await this.http.post<ChatResponse>(
        `${environment.apiUrl}/chat`,
        { message }
      ).toPromise();

      if (response?.text) {
        const assistantMsg: Message = {
          id: Date.now() + 1,
          role: 'assistant',
          content: response.text,
          timestamp: Date.now() / 1000,
          session_id: 'default'
        };
        this.messagesSubject.next([...this.messagesSubject.value, assistantMsg]);
      }

      return response!;
    } finally {
      this.loading = false;
    }
  }

  addMessage(msg: Message): void {
    this.messagesSubject.next([...this.messagesSubject.value, msg]);
  }

  clearMessages(): void {
    this.messagesSubject.next([]);
  }
}
