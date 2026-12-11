import { RenderMode, ServerRoute } from '@angular/ssr';

export const serverRoutes: ServerRoute[] = [
  { path: 'login', renderMode: RenderMode.Client },
  { path: 'employees/new', renderMode: RenderMode.Client },
  { path: 'employees/:id/payslip', renderMode: RenderMode.Client },
  { path: 'employees/:id/edit', renderMode: RenderMode.Client },
  { path: 'employees', renderMode: RenderMode.Client },
  {
    path: '**',
    renderMode: RenderMode.Prerender
  }
];
