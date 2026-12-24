import { CommonModule } from '@angular/common';
import { NgModule } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { ActivationLink } from './components/activation-link';
import { ChangePassword } from './components/change-password';
import { Confirm } from './components/confirm';
import { Field } from './components/field';
import { Pager } from './components/pager';
import { PasswordInput } from './components/password-input';
import { SpaceShell } from './components/space-shell';

const COMPONENTS = [
  ActivationLink,
  ChangePassword,
  Confirm,
  Field,
  Pager,
  PasswordInput,
  SpaceShell,
];

/** Briques d'interface communes aux trois espaces. */
@NgModule({
  declarations: COMPONENTS,
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  exports: [CommonModule, ReactiveFormsModule, RouterModule, ...COMPONENTS],
})
export class SharedModule {}
