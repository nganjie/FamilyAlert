import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  Injector,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { NavigationStart, Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth-service';
import { InactivityService } from '../../core/auth/inactivity-service';
import { IconName } from '../icons';

export interface NavItem {
  path: string;
  label: string;
  icon: IconName;
  exact?: boolean;
  /** Nombre de choses à traiter, affiché s'il n'est pas nul. */
  count?: number;
}

/** Accueil et trois entrées : avec « Menu », cinq cases au plus. */
const BAR_ITEMS = 4;
const WEB_WIDTH = 1024;

/**
 * Cadre d'un espace connecté : menu latéral sur le web, barre du bas et menu plein écran en dessous de 1024 px,
 * avertissement avant la fin de la session.
 */
@Component({
  selector: 'fa-space-shell',
  standalone: false,
  templateUrl: './space-shell.html',
  styleUrl: './space-shell.scss',
  providers: [InactivityService],
  host: {
    '(document:keydown.escape)': 'closeMenu(true)',
    '(window:resize)': 'onResize()',
  },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SpaceShell {
  protected readonly auth = inject(AuthService);
  protected readonly inactivity = inject(InactivityService);
  private readonly injector = inject(Injector);

  /** Établissement, ou nom de l'espace. */
  readonly heading = input.required<string>();
  readonly items = input.required<NavItem[]>();
  readonly accountPath = input.required<string>();
  readonly badge = input<string>();

  protected readonly barItems = computed(() => this.items().slice(0, BAR_ITEMS));
  protected readonly person = computed(() => this.auth.me()?.name ?? this.auth.me()?.email ?? '');
  /** Une adresse e-mail trop longue passe à la ligne avant « @ », pas au milieu d'un mot. */
  protected readonly personParts = computed(() => this.person().split(/(?=@)/));
  protected readonly isMenuOpen = signal(false);
  private readonly side = viewChild.required<ElementRef<HTMLElement>>('side');
  private readonly menuButton = viewChild.required<ElementRef<HTMLElement>>('menuButton');

  constructor() {
    const subscription = inject(Router).events.subscribe((event) => {
      if (event instanceof NavigationStart) {
        this.closeMenu();
      }
    });
    inject(DestroyRef).onDestroy(() => subscription.unsubscribe());
  }

  protected toggleMenu(): void {
    if (this.isMenuOpen()) {
      this.closeMenu(true);
      return;
    }

    this.isMenuOpen.set(true);
    afterNextRender(() => this.side().nativeElement.focus(), { injector: this.injector });
  }

  protected closeMenu(returnsFocus = false): void {
    if (this.isMenuOpen()) {
      this.isMenuOpen.set(false);
      if (returnsFocus) {
        this.menuButton().nativeElement.focus();
      }
    }
  }

  /** Téléphone tourné ou fenêtre agrandie : la page ne doit pas rester bloquée derrière un menu devenu latéral. */
  protected onResize(): void {
    if (window.innerWidth >= WEB_WIDTH) {
      this.closeMenu();
    }
  }
}
