/**
 * Production : adresse publique de l'API, sur son propre sous-domaine. Après un changement, reconstruire
 * le conteneur `web`. Garder `https://` au début et `/api` à la fin.
 */
export const environment = {
  apiBaseUrl: 'https://apifamilyalert.mikroteknetwork.com/api',
};
