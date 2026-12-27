import { Routes } from '@angular/router';
import { Home } from './home/home';

export const routes: Routes = [
  { path: '', component: Home },
  {
    path: 'explore/:id',
    loadComponent: () => import('./explore/explore').then((module) => module.Explore),
  },
  {
    path: 'projects/new',
    loadComponent: () => import('./projects/new-project').then((module) => module.NewProject),
  },
  {
    path: 'projects/:id',
    loadComponent: () => import('./projects/project').then((module) => module.Project),
  },
  {
    path: 'sinapi',
    loadComponent: () =>
      import('./budget/sinapi-publication').then((module) => module.SinapiPublication),
  },
  { path: 'upload', redirectTo: 'projects/new' },
  { path: '**', redirectTo: '' },
];
