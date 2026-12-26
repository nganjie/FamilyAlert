// Contrôle du système de design : contrastes des couleurs, et aucune valeur de style en dur hors de src/styles/.
import { globSync, readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const src = fileURLToPath(new URL('../FamilyAlert.Web/src/', import.meta.url));
const errors = [];

const colors = Object.fromEntries(
  [...readFileSync(`${src}styles/tokens/_colors.scss`, 'utf8').matchAll(/'([\w-]+)': (#\w+)/g)].map(
    ([, name, value]) => [name, value],
  ),
);

function luminance(hex) {
  const [r, g, b] = [1, 3, 5]
    .map((i) => parseInt(hex.slice(i, i + 2), 16) / 255)
    .map((v) => (v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4));
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}

function contrast(a, b) {
  const [light, dark] = [luminance(a), luminance(b)].sort((x, y) => y - x);
  return (light + 0.05) / (dark + 0.05);
}

// Seuil, couleur, puis tous les fonds où elle est posée.
const PAIRS = [
  [4.5, 'ink', ['background', 'surface', 'surface-soft', 'brand-soft', 'danger-soft']],
  [4.5, 'ink', ['amber-soft', 'sky-soft', 'coral-soft']],
  [4.5, 'ink-muted', ['background', 'surface', 'surface-soft']],
  [4.5, 'brand', ['background', 'surface', 'surface-soft', 'brand-soft']],
  [4.5, 'on-brand', ['brand', 'brand-strong', 'danger', 'danger-strong']],
  [4.5, 'danger', ['background', 'surface', 'surface-soft', 'danger-soft']],
  [4.5, 'amber', ['amber-soft', 'surface']],
  [4.5, 'sky', ['sky-soft', 'surface']],
  [4.5, 'coral', ['coral-soft', 'surface']],
  [3, 'control-line', ['background', 'surface', 'surface-soft']],
];

for (const [minimum, front, backs] of PAIRS) {
  for (const back of backs) {
    if (!colors[front] || !colors[back]) {
      errors.push(`Couleur absente des jetons : ${front} ou ${back}.`);
      continue;
    }

    const ratio = contrast(colors[front], colors[back]);
    if (ratio < minimum) {
      errors.push(`Contraste de ${front} sur ${back} : ${ratio.toFixed(2)}, minimum ${minimum}.`);
    }
  }
}

const COLOR =
  /#(?:[\da-f]{8}|[\da-f]{6}|[\da-f]{3,4})(?![\w-])|\b(?:rgb|hsl|hwb|lab|lch|oklab|oklch)a?\(|(?:color|background|border|outline|shadow|fill|stroke)[\w-]*:[^;{}]*\b(?:white|black|red|green|blue|gr[ae]y|orange|yellow)\b/i;
const MEASURE = /\bfont-size:|\bborder-radius:\s*[\d.]/;

for (const file of globSync('**/*.{scss,html,ts}', { cwd: src })) {
  const name = file.replaceAll('\\', '/');
  if (name.endsWith('.spec.ts') || name === 'styles/tokens/_colors.scss') {
    continue;
  }

  readFileSync(src + file, 'utf8')
    .split('\n')
    .forEach((line, index) => {
      if (COLOR.test(line) || (!name.startsWith('styles/') && MEASURE.test(line))) {
        errors.push(`${name}:${index + 1} valeur en dur : ${line.trim()}`);
      }
    });
}

if (errors.length > 0) {
  console.error(errors.join('\n'));
  process.exit(1);
}

console.log(`Styles : ${Object.keys(colors).length} couleurs contrôlées, aucune valeur en dur.`);
