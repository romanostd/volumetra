import { Routes } from '@angular/router';
import { Home } from './home/home';

export const routes: Routes = [
  { path: '', component: Home },
  {
    path: 'explore/:id',
    loadComponent: () => import('./explore/explore').then((module) => module.Explore),
  },
  {
    path: 'upload',
    loadComponent: () => import('./imports/upload').then((module) => module.Upload),
  },
  {
    path: 'models/:id',
    loadComponent: () => import('./imports/imported-model').then((module) => module.ImportedModel),
  },
  { path: '**', redirectTo: '' },
];
