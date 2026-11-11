import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Agent } from '../agent';
import { MarkdownComponent } from 'ngx-markdown';

@Component({
  selector: 'app-chat',
  imports: [FormsModule, MarkdownComponent],
  templateUrl: './chat.html',
  styleUrl: './chat.css'
})
export class Chat {
  private agent = inject(Agent);

  message = '';
  reply = signal('');
  loading = signal(false);
  error = signal('');

  send() {
    const text = this.message.trim();
    if (!text) return;

    this.loading.set(true);
    this.error.set('');
    this.reply.set('');

    this.agent.send(text).subscribe({
      next: res => {
        this.reply.set(res.reply);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Não consegui falar com a API. Ela está rodando?');
        this.loading.set(false);
      }
    });
  }
}