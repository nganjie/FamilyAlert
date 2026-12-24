export type EstablishmentType =
  'public_hospital' | 'private_hospital' | 'health_center' | 'attached_morgue';

export type EstablishmentStatus = 'pending' | 'active' | 'rejected' | 'suspended';

export type Region =
  | 'adamawa'
  | 'centre'
  | 'east'
  | 'far_north'
  | 'littoral'
  | 'north'
  | 'north_west'
  | 'south'
  | 'south_west'
  | 'west';

export const ESTABLISHMENT_TYPES: Record<EstablishmentType, string> = {
  public_hospital: 'Hôpital public',
  private_hospital: 'Clinique ou hôpital privé ou confessionnel',
  health_center: 'Centre médical ou centre de santé',
  attached_morgue: 'Morgue rattachée à un établissement de santé',
};

export const REGIONS: Record<Region, string> = {
  adamawa: 'Adamaoua',
  centre: 'Centre',
  east: 'Est',
  far_north: 'Extrême-Nord',
  littoral: 'Littoral',
  north: 'Nord',
  north_west: 'Nord-Ouest',
  west: 'Ouest',
  south: 'Sud',
  south_west: 'Sud-Ouest',
};

/** Options d'une liste déroulante, dans l'ordre d'affichage. */
export function optionsOf<K extends string>(
  labels: Record<K, string>,
): { value: K; label: string }[] {
  return (Object.keys(labels) as K[]).map((value) => ({ value, label: labels[value] }));
}
