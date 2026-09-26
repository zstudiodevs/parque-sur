import { Routes } from '@angular/router';
import { adminGuard, authGuard, guestGuard } from './guards/auth.guards';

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
      {
        path: 'membership',
        title: 'Mi afiliación · Parque Sur',
        loadComponent: () =>
          import('./pages/my-membership/my-membership').then((m) => m.MyMembership),
      },
      {
        path: 'admin',
        canActivate: [adminGuard],
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'sports' },
          {
            path: 'sports',
            title: 'Deportes · Parque Sur',
            loadComponent: () =>
              import('./pages/admin/sports-list/sports-list').then((m) => m.SportsList),
          },
          {
            path: 'sports/:id',
            title: 'Deporte · Parque Sur',
            loadComponent: () =>
              import('./pages/admin/sport-detail/sport-detail').then((m) => m.SportDetail),
          },
          {
            path: 'plans',
            title: 'Planes · Parque Sur',
            loadComponent: () => import('./pages/admin/plans-list/plans-list').then((m) => m.PlansList),
          },
          {
            path: 'plans/:id',
            title: 'Plan · Parque Sur',
            loadComponent: () =>
              import('./pages/admin/plan-detail/plan-detail').then((m) => m.PlanDetail),
          },
          {
            path: 'memberships',
            title: 'Afiliaciones · Parque Sur',
            loadComponent: () =>
              import('./pages/admin/memberships-list/memberships-list').then((m) => m.MembershipsList),
          },
          {
            path: 'memberships/:id',
            title: 'Afiliación · Parque Sur',
            loadComponent: () =>
              import('./pages/admin/membership-detail/membership-detail').then(
                (m) => m.MembershipDetail,
              ),
          },
        ],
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
