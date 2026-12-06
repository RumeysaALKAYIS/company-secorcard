import type { ScorecardSummary } from '../../api/types';
import { useResource } from '../../api/useResource';
import { AppShell } from '../../ui/AppShell';
import { AlertIcon, ChartIcon } from '../../ui/icons';

/** "2026 Q4" → "Q4"; the first hero card follows the current period's quarter. */
function quarterOf(periodLabel: string): string {
  return /Q[1-4]/.exec(periodLabel)?.[0] ?? 'ÇEYREK';
}

interface HeroCard {
  id: string;
  title: string;
  emptyText: string;
}

function heroCards(summary: ScorecardSummary): HeroCard[] {
  return [
    {
      id: 'target-vs-actual',
      title: `${quarterOf(summary.periodLabel)} HEDEFİ → GERÇEKLEŞEN`,
      emptyText: 'Henüz hedef girilmedi',
    },
    { id: 'open-pipeline', title: 'AÇIK TEKLİF HATTI', emptyText: 'Henüz teklif yok' },
    { id: 'month-net', title: 'BU AY GELİR − GİDER', emptyText: 'Henüz gelir veya gider yok' },
    { id: 'overdue', title: 'GECİKEN TAHSİLAT', emptyText: 'Geciken tahsilat yok' },
  ];
}

function PageHeading() {
  return <h1 className="page-title">Çeyreğin durumu</h1>;
}

function KarneLoading() {
  return (
    <>
      <PageHeading />
      <div role="status" className="karne-loading">
        <span className="visually-hidden">Karne yükleniyor</span>
        <div className="card-grid" aria-hidden="true">
          {[0, 1, 2, 3].map((i) => (
            <div key={i} className="card card--skeleton">
              <span className="skeleton skeleton--short" />
              <span className="skeleton skeleton--value" />
              <span className="skeleton" />
            </div>
          ))}
        </div>
        <div className="panel panel--skeleton" aria-hidden="true">
          <span className="skeleton skeleton--short" />
          <span className="skeleton skeleton--block" />
        </div>
      </div>
    </>
  );
}

function KarneError({ correlationId, onRetry }: { correlationId: string | undefined; onRetry: () => void }) {
  return (
    <>
      <PageHeading />
      <div role="alert" className="card card--error">
        <AlertIcon size={32} strokeWidth={1.8} />
        <h2 className="error-title">Karne yüklenemedi</h2>
        <p>
          Beklenmeyen bir hata oluştu. Sorun sürerse bu kodu destekle paylaşın:{' '}
          <code className="correlation-id">{correlationId ?? 'bilinmiyor'}</code>
        </p>
        <button type="button" className="button button--primary" onClick={onRetry}>
          Tekrar dene
        </button>
      </div>
    </>
  );
}

function KarneSummary({ summary }: { summary: ScorecardSummary }) {
  return (
    <>
      <PageHeading />
      <p className="page-subtitle">
        {/* The phone bar has no page title (mockup "Karne — telefon"): the period moves here. */}
        <span className="page-subtitle__period">{summary.periodLabel} · </span>
        Tüm tutarlar KDV hariç · Henüz veri yok
      </p>
      <div className="card-grid">
        {heroCards(summary).map((card) => (
          <section key={card.id} className="card" aria-labelledby={`card-${card.id}`}>
            <h2 id={`card-${card.id}`} className="card__title">
              {card.title}
            </h2>
            {/* Decorative: the empty text below says there is no value (VERIFY 1, V-3). */}
            <p className="card__value card__value--empty" aria-hidden="true">
              —
            </p>
            <p className="card__empty">{card.emptyText}</p>
          </section>
        ))}
      </div>
      <section className="panel" aria-labelledby="chart-title">
        <h2 id="chart-title" className="card__title">
          AYLIK HEDEF VS GERÇEKLEŞME — SON 6 AY
        </h2>
        <div className="chart-empty">
          <ChartIcon size={32} className="chart-empty__icon" />
          <p className="chart-empty__title">Karne henüz boş</p>
          <p className="chart-empty__text">
            Hedefler girildikçe ve tahsilatlar işlendikçe grafik burada oluşur. Gerçekleşme elle girilmez;
            zincirden akar.
          </p>
        </div>
      </section>
    </>
  );
}

/** Karne shell (spec 0001, R7): empty / loading / error states over GET /api/scorecard/summary. */
export function KarnePage() {
  const { state, reload } = useResource<ScorecardSummary>('/api/scorecard/summary');
  return (
    <AppShell pageTitle="Karne">
      {state.status === 'loading' && <KarneLoading />}
      {state.status === 'error' && <KarneError correlationId={state.correlationId} onRetry={reload} />}
      {state.status === 'success' && <KarneSummary summary={state.data} />}
    </AppShell>
  );
}
