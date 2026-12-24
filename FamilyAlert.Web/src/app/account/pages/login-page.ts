import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Task } from '../../core/api/task';
import { safeReturnUrl } from '../../core/auth/auth-guards';
import { AuthService, PendingCode } from '../../core/auth/auth-service';
import { EMAIL, readyToSend } from '../../shared/forms';

@Component({
  selector: 'fa-login-page',
  standalone: false,
  templateUrl: './login-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly query = inject(ActivatedRoute).snapshot.queryParamMap;
  private readonly forms = inject(NonNullableFormBuilder);

  protected readonly form = this.forms.group({
    email: ['', EMAIL],
    password: ['', Validators.required],
    isPersonalDevice: [false],
  });
  protected readonly codeForm = this.forms.group({
    code: ['', [Validators.required, Validators.pattern(/^\s*(\d\s*){6}$/)]],
  });
  protected readonly pending = signal<PendingCode | null>(null);
  protected readonly sending = new Task();
  protected readonly hasExpired = this.query.has('fin');

  protected async submit(event?: Event): Promise<void> {
    if (!readyToSend(this.form, event)) {
      return;
    }

    const { email, password, isPersonalDevice } = this.form.getRawValue();
    await this.sending.run(async () => {
      this.codeForm.reset();
      this.pending.set(await this.auth.login(email.trim(), password, isPersonalDevice));
    });
    await this.leaveIfSignedIn();
  }

  protected async submitCode(event: Event): Promise<void> {
    if (!readyToSend(this.codeForm, event)) {
      return;
    }

    const code = this.codeForm.getRawValue().code.replace(/\s/g, '');
    await this.sending.run(() => this.auth.verifyCode(this.pending()!, code));
    await this.leaveIfSignedIn();
  }

  protected back(): void {
    this.sending.reset();
    this.pending.set(null);
  }

  private async leaveIfSignedIn(): Promise<void> {
    if (this.auth.isSignedIn()) {
      await this.router.navigateByUrl(safeReturnUrl(this.query.get('retour')) ?? this.auth.home());
    }
  }
}
