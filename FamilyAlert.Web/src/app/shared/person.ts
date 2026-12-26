export type Sex = 'male' | 'female' | 'undetermined';

export const SEX_LABELS: Record<Sex, string> = {
  female: 'Femme',
  male: 'Homme',
  undetermined: 'Non déterminé',
};
