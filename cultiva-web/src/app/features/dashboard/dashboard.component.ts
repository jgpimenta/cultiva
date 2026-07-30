// features/dashboard/dashboard.component.ts
import { Component, OnInit } from '@angular/core';
import { AutenticacaoService } from '../../core/services/autenticacao.service';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  template: `<h1>Dashboard</h1>`
})
export class DashboardComponent implements OnInit {
  constructor(private autenticacaoService: AutenticacaoService) {}

  ngOnInit(): void {
    this.autenticacaoService.verPerfil().subscribe({
      next: (dados) => console.log('Perfil retornado:', dados),
      error: (erro) => console.error('Erro ao chamar endpoint protegido:', erro)
    });
  }
}

