import { CommonModule } from '@angular/common';
import { NgModule } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { ActivationLink } from './components/activation-link';
import { BarList } from './components/bar-list';
import { Brand } from './components/brand';
import { ChangePassword } from './components/change-password';
import { ColumnChart } from './components/column-chart';
import { Confirm } from './components/confirm';
import { ErrorMessage } from './components/error';
import { EstablishmentFields } from './components/establishment-fields';
import { Field } from './components/field';
import { Icon } from './components/icon';
import { Initials } from './components/initials';
import { MainContent } from './components/main-content';
import { Notice } from './components/notice';
import { PageState } from './components/page-state';
import { Pager } from './components/pager';
import { PasswordInput } from './components/password-input';
import { SkipLink } from './components/skip-link';
import { SpaceShell } from './components/space-shell';
import { Toast } from './components/toast';

const COMPONENTS = [
  ActivationLink,
  BarList,
  Brand,
  ChangePassword,
  ColumnChart,
  Confirm,
  ErrorMessage,
  EstablishmentFields,
  Field,
  Icon,
  Initials,
  MainContent,
  Notice,
  PageState,
  Pager,
  PasswordInput,
  SkipLink,
  SpaceShell,
  Toast,
];

/** Briques d'interface communes aux trois espaces. */
@NgModule({
  declarations: COMPONENTS,
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  exports: [CommonModule, ReactiveFormsModule, RouterModule, ...COMPONENTS],
})
export class SharedModule {}
