import { Routes } from '@angular/router';
import { Home } from './home/home';

export const routes: Routes = [
  { path: '', component: Home },
  {
    path: 'explore/:id',
    loadComponent: () => import('./explore/explore').then((module) => module.Explore),
  },
  { path: '**', redirectTo: '' },
];
