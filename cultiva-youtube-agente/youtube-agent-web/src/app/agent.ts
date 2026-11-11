import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface ChatResponse {
  reply: string;
}

@Injectable({ providedIn: 'root' })
export class Agent {
  private http = inject(HttpClient);
  private url = 'http://localhost:5016/api/agent/chat';

  send(message: string): Observable<ChatResponse> {
    return this.http.post<ChatResponse>(this.url, { message });
  }
}