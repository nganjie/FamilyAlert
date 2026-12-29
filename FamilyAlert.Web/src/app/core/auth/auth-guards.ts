import { inject } from '@angular/core';
import { CanMatchFn, Router, UrlTree } from '@angular/router';
import { AuthService } from './auth-service';
import { Permission } from './models';

/** Adresse interne à rouvrir après la connexion. Une adresse d'un autre site est ignorée. */
export function safeReturnUrl(value: string | null): string | null {
  return value !== null && /^\/(?![/\\])/.test(value) && !value.startsWith('/connexion')
    ? value
    : null;
}

/** Avant le téléchargement du code d'un espace : une personne connectée, du bon type. */
function spaceGuard(forSuperAdmin: boolean): CanMatchFn {
  return async (): Promise<boolean | UrlTree> => {
    const auth = inject(AuthService);
    const router = inject(Router);
    const url = router.currentNavigation()?.extractedUrl.toString() ?? '/';
    if (!(await auth.restore())) {
      return router.createUrlTree(['/connexion'], { queryParams: { retour: url } });
    }

    return auth.me()!.is_super_admin === forSuperAdmin || router.parseUrl(auth.home());
  };
}

export const workspaceGuard = spaceGuard(false);
export const superAdminGuard = spaceGuard(true);

/** Une seule des permissions suffit. L'interface masque ce que la personne ne peut pas faire ; l'API reste seule juge. */
export function permissionGuard(...permissions: Permission[]): CanMatchFn {
  return () => {
    const auth = inject(AuthService);
    return permissions.some((p) => auth.can(p)) || inject(Router).parseUrl(auth.home());
  };
}

/** Une personne déjà connectée ne revoit pas la page de connexion. */
export const guestGuard: CanMatchFn = async () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const retour = router.currentNavigation()?.extractedUrl.queryParamMap.get('retour') ?? null;
  return (await auth.restore()) ? router.parseUrl(safeReturnUrl(retour) ?? auth.home()) : true;
};
