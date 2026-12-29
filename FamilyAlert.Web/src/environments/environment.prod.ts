/**
 * Production : adresse publique de l'API, sur son propre sous-domaine. À remplacer avant la mise en ligne,
 * puis reconstruire le conteneur `web`. Garder `https://` au début et `/api` à la fin.
 */
export const environment = {
  apiBaseUrl: 'https://api.example.com/api',
};
