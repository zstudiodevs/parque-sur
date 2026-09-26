import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './guards/auth.guards';

// El orden importa: '/' debe encajar primero con el layout con sesión para que el authGuard
// redirija a /login. Un padre con path '' encaja con la URL vacía aunque ningún hijo lo haga.
export const routes: Routes = [
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./layouts/main-layout/main-layout').then((m) => m.MainLayout),
    children: [
      {
        path: '',
        pathMatch: 'full',
        title: 'Inicio · Parque Sur',
        loadComponent: () => import('./pages/home/home').then((m) => m.Home),
      },
    ],
  },
  {
    path: '',
    canActivate: [guestGuard],
    loadComponent: () => import('./layouts/auth-layout/auth-layout').then((m) => m.AuthLayout),
    children: [
      {
        path: 'login',
        title: 'Iniciar sesión · Parque Sur',
        loadComponent: () => import('./pages/login/login').then((m) => m.Login),
      },
      {
        path: 'register',
        title: 'Crear cuenta · Parque Sur',
        loadComponent: () => import('./pages/register/register').then((m) => m.Register),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
