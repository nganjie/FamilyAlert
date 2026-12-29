import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Task } from '../../../core/api/task';
import { AuthService } from '../../../core/auth/auth-service';
import { CaseListItem } from '../../data-access/cases';
import { CasesApi } from '../../data-access/cases-api';
import { ToDoService } from '../../data-access/to-do-service';

const LATEST_COUNT = 5;

/** Ce qui attend la personne, derniers dossiers et accès aux pages. */
@Component({
  selector: 'fa-workspace-home-page',
  standalone: false,
  template: `
    <div class="page">
      <div class="page-header">
        <div>
          <h1>Bonjour {{ auth.me()?.name }}</h1>
          <p>{{ auth.me()?.establishment_name }}</p>
        </div>
        <div class="shortcuts">
          @if (auth.can('edit_cases')) {
            <a class="btn" routerLink="/espace/dossiers/nouveau">
              <svg faIcon="plus"></svg>Nouveau cas
            </a>
          }
          @if (auth.can('record_feedback')) {
            <a class="btn btn-secondary" routerLink="/espace/appels/nouveau">
              <svg faIcon="phone"></svg>Nouvel appel
            </a>
          }
        </div>
      </div>
      @for (list of toDo(); track list.title) {
        <section class="card">
          <div class="to-do">
            <span class="icon-tile" [attr.data-tone]="list.tone">
              <svg [faIcon]="list.icon"></svg>
            </span>
            <div>
              <h2>{{ list.title }}</h2>
              <p class="muted">{{ list.detail }}</p>
            </div>
          </div>
          <fa-case-rows [cases]="list.cases" [step]="list.step" />
          @if (list.total > list.cases.length) {
            <p class="muted">
              Et {{ list.total - list.cases.length }} de plus, dans la liste des dossiers.
            </p>
          }
        </section>
      }
      @if (calls(); as list) {
        <section class="card">
          <div class="to-do">
            <span class="icon-tile" data-tone="coral"><svg faIcon="phone"></svg></span>
            <div>
              <h2>Appels à traiter</h2>
              <p class="muted">Le plus ancien en premier</p>
            </div>
          </div>
          <fa-feedback-list [feedbacks]="list.feedbacks" />
          @if (list.total > list.feedbacks.length) {
            <p>
              <a class="with-icon" routerLink="/espace/appels">
                Voir les {{ list.total }} appels à traiter
              </a>
            </p>
          }
        </section>
      }
      @if (matches(); as list) {
        <section class="card">
          <div class="to-do">
            <span class="icon-tile" data-tone="amber"><svg faIcon="search"></svg></span>
            <div>
              <h2>Pistes à examiner</h2>
              <p class="muted">Des demandes de recherche qui ressemblent à vos dossiers</p>
            </div>
          </div>
          <fa-match-rows [matches]="list.matches" />
          @if (list.total > list.matches.length) {
            <p>
              <a class="with-icon" routerLink="/espace/pistes">
                Voir les {{ list.total }} pistes à examiner
              </a>
            </p>
          }
        </section>
      }
      @if (auth.can('read_cases')) {
        <section class="card">
          <div class="page-header">
            <h2>Derniers dossiers</h2>
            <a class="with-icon" routerLink="/espace/dossiers">Tous les dossiers</a>
          </div>
          <fa-page-state [task]="latest" (retry)="load()" />
          @if (latest.value(); as cases) {
            @if (cases.length > 0) {
              <fa-case-rows [cases]="cases" />
            } @else {
              <p class="empty"><svg faIcon="folder-open"></svg>Aucun dossier pour l'instant.</p>
            }
          }
        </section>
      }
      <ul class="links">
        @for (link of links(); track link.path) {
          <li>
            <a [routerLink]="link.path">
              <span class="icon-tile" [attr.data-tone]="link.tone">
                <svg [faIcon]="link.icon"></svg>
              </span>
              <span>
                <strong>{{ link.label }}</strong>
                <small>{{ link.detail }}</small>
              </span>
              <svg faIcon="chevron-right"></svg>
            </a>
          </li>
        }
      </ul>
    </div>
  `,
  styleUrl: './home-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class WorkspaceHomePage {
  private readonly api = inject(CasesApi);
  private readonly toDoService = inject(ToDoService);

  protected readonly auth = inject(AuthService);
  protected readonly latest = new Task<CaseListItem[]>();
  protected readonly toDo = computed(() => {
    const value = this.toDoService.loading.value();
    return value
      ? [
          {
            ...value.to_approve,
            title: 'À valider',
            detail: 'Le plus ancien en premier',
            icon: 'clipboard-check' as const,
            tone: 'amber',
            step: 'valider' as const,
          },
          {
            ...value.to_correct,
            title: 'À corriger',
            detail: 'Le motif est indiqué dans le dossier',
            icon: 'pencil' as const,
            tone: 'coral',
            step: undefined,
          },
          {
            ...value.to_publish,
            title: 'À publier',
            detail: 'Avis approuvés, pas encore visibles par le public',
            icon: 'globe' as const,
            tone: 'sky',
            step: undefined,
          },
          {
            ...value.to_check,
            title: 'Diffusion à vérifier',
            detail: 'Envoi en échec, ou avis à retirer',
            icon: 'radio' as const,
            tone: 'coral',
            step: undefined,
          },
          {
            ...value.quiet,
            title: 'Sans nouvelle',
            detail: "En ligne depuis un moment, sans appel ni action. L'avis est-il d'actualité ?",
            icon: 'clock' as const,
            tone: 'amber',
            step: undefined,
          },
        ].filter((list) => list.total > 0)
      : [];
  });
  protected readonly calls = computed(() => {
    const list = this.toDoService.loading.value()?.feedback;
    return list && list.total > 0 ? list : null;
  });
  protected readonly matches = computed(() => {
    const list = this.toDoService.loading.value()?.matches;
    return list && list.total > 0 ? list : null;
  });
  protected readonly links = computed(() => [
    ...(this.auth.can('read_cases') || this.auth.can('administer')
      ? [
          {
            path: '/espace/resultats',
            label: 'Résultats',
            detail: 'Avis consultés, appels reçus, dossiers clôturés',
            icon: 'chart-column' as const,
            tone: 'teal',
          },
        ]
      : []),
    ...(this.auth.can('administer')
      ? [
          {
            path: '/espace/reglages/utilisateurs',
            label: 'Utilisateurs',
            detail: 'Ajouter une personne, changer ses rôles',
            icon: 'users-round' as const,
            tone: 'teal',
          },
          {
            path: '/espace/reglages/roles',
            label: 'Rôles',
            detail: 'Choisir ce que chacun peut faire',
            icon: 'shield-check' as const,
            tone: 'sky',
          },
          {
            path: '/espace/reglages/types-de-cas',
            label: 'Types de cas',
            detail: 'Choisir les situations, les informations et le texte des avis',
            icon: 'clipboard-list' as const,
            tone: 'amber',
          },
          {
            path: '/espace/reglages/medias',
            label: 'Médias',
            detail: 'Radios et journaux qui reçoivent vos avis',
            icon: 'radio' as const,
            tone: 'sky',
          },
          {
            path: '/espace/reglages/etablissement',
            label: 'Établissement',
            detail: 'Téléphone, e-mail et adresse officiels',
            icon: 'hospital' as const,
            tone: 'coral',
          },
          {
            path: '/espace/reglages/journal',
            label: 'Journal',
            detail: 'Qui a fait quoi, et quand',
            icon: 'history' as const,
            tone: 'neutral',
          },
        ]
      : []),
    {
      path: '/espace/mon-compte',
      label: 'Mon compte',
      detail: 'Coordonnées et mot de passe',
      icon: 'user-round' as const,
      tone: 'neutral',
    },
  ]);

  constructor() {
    if (this.auth.can('read_cases')) {
      void this.load();
      void this.toDoService.refresh();
    }
  }

  protected load(): Promise<boolean> {
    return this.latest.run(async () => (await this.api.search({ limit: LATEST_COUNT })).data);
  }
}
