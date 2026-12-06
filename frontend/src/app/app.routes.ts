import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    title: 'The Newest · Hacker News',
    loadComponent: () =>
      import('./features/stories/stories-page/stories-page').then((m) => m.StoriesPage),
  },
  { path: '**', redirectTo: '' },
];
