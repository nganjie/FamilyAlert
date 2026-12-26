/** Adresse complète de la page publique d'un avis, à partager ou à copier. */
export function releaseUrl(code: string): string {
  return `${location.origin}/avis/${code}`;
}
