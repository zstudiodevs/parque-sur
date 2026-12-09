import { Routes } from '@angular/router';
import { adminGuard, authGuard, guestGuard, staffGuard } from './guards/auth.guards';

// El orden importa: '/' debe encajar primero con el layout con sesión para que el authGuard
// redirija a /login. Un padre con path '' encaja con la URL vacía aunque ningún hijo lo haga.
export const routes: Routes = [
  // Pública: con o sin sesión (la enlaza el registro)
  {
    path: 'privacy',
    title: 'Privacidad y términos · Parque Sur',
    loadComponent: () => import('./pages/privacy/privacy').then((m) => m.Privacy),
  },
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
        path: 'profile',
        title: 'Mi perfil · Parque Sur',
        loadComponent: () => import('./pages/profile/profile').then((m) => m.Profile),
      },
      {
        path: 'matches/:matchId',
        title: 'Partido · Parque Sur',
        loadComponent: () => import('./pages/matches/match-detail').then((m) => m.MatchDetail),
      },
      {
        path: 'events/:eventId',
        title: 'Evento · Parque Sur',
        loadComponent: () => import('./pages/events/event-detail').then((m) => m.EventDetail),
      },
      {
        path: 'notifications',
        title: 'Notificaciones · Parque Sur',
        loadComponent: () =>
          import('./pages/notifications/notifications').then((m) => m.Notifications),
      },
      {
        path: 'coach',
        title: 'Mis categorías · Parque Sur',
        loadComponent: () => import('./pages/coach/coach-dashboard').then((m) => m.CoachDashboard),
      },
      {
        path: 'committee',
        title: 'Subcomisión · Parque Sur',
        loadComponent: () =>
          import('./pages/committee/committee-dashboard').then((m) => m.CommitteeDashboard),
      },
      {
        path: 'coach/categories/:categoryId',
        title: 'Plantel · Parque Sur',
        loadComponent: () =>
          import('./pages/coach/category-roster/category-roster').then((m) => m.CategoryRoster),
      },
      {
        path: 'membership',
        title: 'Mi afiliación · Parque Sur',
        loadComponent: () =>
          import('./pages/my-membership/my-membership').then((m) => m.MyMembership),
      },
      {
        path: 'admin',
        // Admin y Secretaría; "Personal" solo Admin
        canActivate: [staffGuard],
        children: [
          {
            path: '',
            pathMatch: 'full',
            title: 'Panel · Parque Sur',
            loadComponent: () =>
              import('./pages/admin/dashboard/dashboard').then((m) => m.Dashboard),
          },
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
            loadComponent: () =>
              import('./pages/admin/plans-list/plans-list').then((m) => m.PlansList),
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
              import('./pages/admin/memberships-list/memberships-list').then(
                (m) => m.MembershipsList,
              ),
          },
          {
            path: 'memberships/:id',
            title: 'Afiliación · Parque Sur',
            loadComponent: () =>
              import('./pages/admin/membership-detail/membership-detail').then(
                (m) => m.MembershipDetail,
              ),
          },
          {
            path: 'debtors',
            title: 'Cuotas · Parque Sur',
            loadComponent: () =>
              import('./pages/admin/debtors-list/debtors-list').then((m) => m.DebtorsList),
          },
          {
            path: 'enrollments',
            title: 'Inscripciones · Parque Sur',
            loadComponent: () =>
              import('./pages/admin/enrollments-list/enrollments-list').then(
                (m) => m.EnrollmentsList,
              ),
          },
          {
            path: 'staff',
            title: 'Personal · Parque Sur',
            canActivate: [adminGuard],
            loadComponent: () => import('./pages/admin/staff/staff').then((m) => m.Staff),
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
      {
        path: 'forgot-password',
        title: 'Recuperar contraseña · Parque Sur',
        loadComponent: () =>
          import('./pages/forgot-password/forgot-password').then((m) => m.ForgotPassword),
      },
      {
        path: 'reset-password',
        title: 'Contraseña nueva · Parque Sur',
        loadComponent: () =>
          import('./pages/reset-password/reset-password').then((m) => m.ResetPassword),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
