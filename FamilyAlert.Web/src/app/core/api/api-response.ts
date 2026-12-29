/** Enveloppe de toutes les réponses de l'API (docs/BACKEND.md). */
export interface ApiResponse<T> {
  success: boolean;
  error_code: string | null;
  data: T | null;
}
