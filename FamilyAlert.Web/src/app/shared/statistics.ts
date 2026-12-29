import { ChartPoint } from './components/column-chart';

export type StatisticsPeriod = 'month' | 'quarter' | 'year';

export const PERIODS: { value: StatisticsPeriod; label: string }[] = [
  { value: 'month', label: '30 jours' },
  { value: 'quarter', label: '3 mois' },
  { value: 'year', label: '12 mois' },
];

export interface AudienceTotals {
  views: number;
  shares: number;
}

/** Une date sans heure est la même partout : elle n'est pas décalée à l'heure de l'appareil. */
function format(day: string, options: Intl.DateTimeFormatOptions): string {
  return new Intl.DateTimeFormat('fr', { ...options, timeZone: 'UTC' }).format(
    new Date(`${day}T00:00:00Z`),
  );
}

export function chartPoints(
  trend: { start: string; views: number }[],
  period: StatisticsPeriod,
): ChartPoint[] {
  return trend.map(({ start, views }) => {
    const short = format(
      start,
      period === 'year' ? { month: 'short' } : { day: 'numeric', month: 'short' },
    );
    const label =
      period === 'month'
        ? `le ${short}`
        : period === 'quarter'
          ? `du ${short} au ${format(addDays(start, 6), { day: 'numeric', month: 'short' })}`
          : `en ${format(start, { month: 'long', year: 'numeric' })}`;
    return { short, label, value: views };
  });
}

function addDays(day: string, count: number): string {
  const date = new Date(`${day}T00:00:00Z`);
  date.setUTCDate(date.getUTCDate() + count);
  return date.toISOString().slice(0, 10);
}

/** « 45 min », « 3 h » ou « 5 jours ». */
export function readableDuration(hours: number | null): string {
  if (hours === null) {
    return '—';
  }

  if (hours < 1) {
    return `${Math.max(1, Math.round(hours * 60))} min`;
  }

  return hours < 48 ? `${Math.round(hours)} h` : `${Math.round(hours / 24)} jours`;
}
