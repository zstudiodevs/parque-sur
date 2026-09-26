import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

/**
 * Layout de las pantallas sin sesión (login, registro).
 * Móvil: pantalla completa. Tablet: tarjeta centrada. Desktop: panel de marca + formulario.
 */
@Component({
  selector: 'app-auth-layout',
  imports: [RouterOutlet],
  templateUrl: './auth-layout.html',
  styleUrl: './auth-layout.scss',
})
export class AuthLayout {}
