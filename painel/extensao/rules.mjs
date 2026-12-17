// A fresh installation must not inherit the developer's personal rules.
// Existing installations still fail closed using their cached configuration.
export const defaults = [];
export function hostname(url) {
  try { const u = new URL(url); return ['http:', 'https:'].includes(u.protocol) ? u.hostname.replace(/\.$/, '').toLowerCase() : ''; }
  catch { return ''; }
}
export function matches(host, domain) { return host === domain || host.endsWith('.' + domain); }
const SEGMENT = /^[a-z0-9._@-]{1,100}$/;
// Site plus up to three simple path segments, the same shape the panel accepts.
// Anything unusual stops the path there, so a sample never carries raw URL text.
export function target(url) {
  try {
    const u = new URL(url);
    if (!['http:', 'https:'].includes(u.protocol)) return '';
    const host = u.hostname.replace(/\.$/, '').toLowerCase();
    const segments = [];
    for (const raw of u.pathname.split('/').filter(Boolean)) {
      let segment;
      try { segment = decodeURIComponent(raw).toLowerCase(); } catch { break; }
      if (segments.length === 3 || !SEGMENT.test(segment)) break;
      segments.push(segment);
    }
    return segments.length ? host + '/' + segments.join('/') : host;
  } catch { return ''; }
}
function split(entry) {
  const slash = entry.indexOf('/');
  return slash < 0 ? [entry, []] : [entry.slice(0, slash), entry.slice(slash + 1).split('/')];
}
// Mirrors Engine.Match: whole path segments only ("/reel" never covers "/reels"); '*' is one segment.
export function matchesTarget(value, entry) {
  const [host, have] = split(value), [domain, want] = split(entry);
  if (!host || !matches(host, domain) || want.length > have.length) return false;
  return want.every((segment, i) => segment === '*' || segment === have[i]);
}
export function matchingRule(url, rules) {
  const value = target(url);
  const matching = rules.filter(r => r.domains.some(d => matchesTarget(value, d)));
  return matching.find(r => r.blocked) || matching[0];
}
const escape = text => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
// Chrome rejects the whole rule update if one regex passes its memory limit, so no {1,100} here.
function networkCondition(entry) {
  const [domain, path] = split(entry);
  if (!path.length) return { urlFilter: '||' + domain + '^' };
  const segments = path.map(segment => segment === '*' ? '[^/?#]+' : escape(segment)).join('/');
  return { regexFilter: '^https?://([^/?#]*\\.)?' + escape(domain) + '/' + segments + '([/?#]|$)', isUrlFilterCaseSensitive: false };
}
export function networkRules(rules) {
  let id = 1;
  return [...new Set(rules.filter(r => r.blocked).flatMap(r => r.domains))].sort().map(domain => ({
    id: id++, priority: 1, action: { type: 'block' },
    condition: { ...networkCondition(domain), resourceTypes: ['main_frame', 'sub_frame'] }
  }));
}
export const OFFLINE_REASON = 'Painel local desconectado';
export function failClosed(rules) { return rules.map(r => ({ ...r, blocked: true, reason: OFFLINE_REASON })); }
// Temporary restrictions first, then time limits (they change during the day); permanent blocks go last.
const rank = rule => rule.temporaryUntil > 0 ? 0 : rule.always ? 2 : 1;
export function displayOrder(rules) {
  return rules.map((rule, index) => ({ rule, index }))
    .sort((a, b) => rank(a.rule) - rank(b.rule) || a.index - b.index)
    .map(item => item.rule);
}
export function studySession(rules, now = Date.now()) {
  const studying = rules.filter(rule => rule.focusUntil * 1000 > now);
  if (!studying.length) return null;
  return { until: Math.max(...studying.map(rule => rule.focusUntil)) * 1000, rules: studying };
}
const pad = value => String(value).padStart(2, '0');
export function clockTime(ms) { const date = new Date(ms); return pad(date.getHours()) + ':' + pad(date.getMinutes()); }
export function dayTime(ms) { const date = new Date(ms); return pad(date.getDate()) + '/' + pad(date.getMonth() + 1) + ' às ' + clockTime(ms); }
export function remaining(ms) {
  const minutes = Math.max(1, Math.ceil(ms / 60000));
  return minutes >= 60 ? Math.floor(minutes / 60) + 'h ' + pad(minutes % 60) + 'min' : minutes + ' min';
}
