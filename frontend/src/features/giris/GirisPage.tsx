import { useState, type SyntheticEvent } from 'react';
import { useNavigate } from 'react-router';
import { session, type LoginResult } from '../../auth/session';
import { useSession } from '../../auth/useSession';
import { AlertIcon, LockIcon } from '../../ui/icons';
import { Logo } from '../../ui/Sidebar';

type FormState = 'idle' | 'submitting' | LoginResult['kind'];

function Message({ state, correlationId }: { state: FormState; correlationId: string | undefined }) {
  switch (state) {
    case 'invalid':
      return (
        <p role="alert" className="message message--error">
          <AlertIcon />
          <span>E-posta veya parola hatalı.</span>
        </p>
      );
    case 'locked':
      return (
        <p role="alert" className="message message--warning">
          <LockIcon />
          <span>Çok fazla başarısız deneme. Lütfen 15 dakika sonra tekrar deneyin.</span>
        </p>
      );
    case 'failed':
      return (
        <p role="alert" className="message message--error">
          <AlertIcon />
          <span>
            Giriş şu anda yapılamıyor. Lütfen biraz sonra tekrar deneyin.
            {correlationId !== undefined && <> Destek kodu: {correlationId}</>}
          </span>
        </p>
      );
    default:
      return null;
  }
}

/** Giriş (spec 0001, R1–R4): normal · gönderiliyor · hatalı · kilitli · oturum doldu. */
export function GirisPage() {
  const { expired } = useSession();
  const navigate = useNavigate();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [state, setState] = useState<FormState>('idle');
  const [correlationId, setCorrelationId] = useState<string | undefined>(undefined);

  const submitting = state === 'submitting';
  const locked = state === 'locked';

  const onSubmit = async (event: SyntheticEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (submitting || locked) return;
    setState('submitting');
    const result = await session.login({ email: email.trim(), password });
    if (result.kind === 'ok') {
      void navigate('/karne', { replace: true });
      return;
    }
    setCorrelationId(result.kind === 'failed' ? result.correlationId : undefined);
    setState(result.kind);
  };

  return (
    <div className="login-page">
      <Logo />
      <main className="login-card">
        <h1 className="login-card__title">Giriş yap</h1>
        <p className="login-card__subtitle">Kurum hesabınızla devam edin.</p>
        {expired && state === 'idle' && (
          <p role="status" className="message message--info">
            Oturumunuzun süresi doldu. Lütfen tekrar giriş yapın.
          </p>
        )}
        <Message state={state} correlationId={correlationId} />
        <form className="login-form" onSubmit={(event) => void onSubmit(event)}>
          <label className="field">
            <span className="field__label">E-posta</span>
            <input
              className="field__input"
              type="email"
              name="email"
              autoComplete="username"
              required
              value={email}
              onChange={(event) => {
                setEmail(event.target.value);
                // The lock is per e-mail: another address may try again.
                if (locked) setState('idle');
              }}
            />
          </label>
          <label className="field">
            <span className="field__label">Parola</span>
            <input
              className="field__input"
              type="password"
              name="password"
              autoComplete="current-password"
              required
              value={password}
              onChange={(event) => {
                setPassword(event.target.value);
              }}
            />
          </label>
          <button type="submit" className="button button--primary button--block" disabled={submitting || locked}>
            {submitting ? 'Giriş yapılıyor…' : 'Giriş yap'}
          </button>
        </form>
        <p className="login-card__footnote">Google ve Microsoft ile giriş yakında.</p>
      </main>
    </div>
  );
}
