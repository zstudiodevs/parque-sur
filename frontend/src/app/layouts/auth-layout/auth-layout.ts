import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ClubLogo } from '../../components/club-logo/club-logo';

/**
 * Layout de las pantallas sin sesión (login, registro).
 * Móvil: pantalla completa. Tablet: tarjeta centrada. Desktop: panel de marca + formulario.
 */
@Component({
  selector: 'app-auth-layout',
  imports: [RouterOutlet, ClubLogo],
  templateUrl: './auth-layout.html',
  styleUrl: './auth-layout.scss',
})
export class AuthLayout {}
