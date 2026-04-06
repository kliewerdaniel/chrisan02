import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';

@Injectable({ providedIn: 'root' })
export class MemoryService {
  private memories: Record<string, string> = {};

  constructor(private http: HttpClient) {}

  async loadMemories(): Promise<Record<string, string>> {
    try {
      this.memories = await this.httpGet<Record<string, string>>(`${environment.apiUrl}/memories`);
    } catch {
      this.memories = {};
    }
    return this.memories;
  }

  async updateMemories(memories: Record<string, string>): Promise<void> {
    await this.httpPut(`${environment.apiUrl}/memories`, { memories });
    this.memories = memories;
  }

  async clearMemories(): Promise<void> {
    await this.httpDelete(`${environment.apiUrl}/memories`);
    this.memories = {};
  }

  getMemories(): Record<string, string> {
    return this.memories;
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

  private httpDelete(url: string): Promise<any> {
    return new Promise((resolve, reject) => {
      this.http.delete(url).subscribe({ next: resolve, error: reject });
    });
  }
}
