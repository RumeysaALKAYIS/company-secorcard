import { Navigate, Route, Routes } from 'react-router';
import { GuestOnlyRoute, ProtectedRoute } from './auth/ProtectedRoute';
import { GirisPage } from './features/giris/GirisPage';
import { KarnePage } from './features/karne/KarnePage';

/** Routes (spec 0001): /giris, /karne; everything else → /karne (which guards itself). */
export function App() {
  return (
    <Routes>
      <Route
        path="/giris"
        element={
          <GuestOnlyRoute>
            <GirisPage />
          </GuestOnlyRoute>
        }
      />
      <Route
        path="/karne"
        element={
          <ProtectedRoute>
            <KarnePage />
          </ProtectedRoute>
        }
      />
      <Route path="*" element={<Navigate to="/karne" replace />} />
    </Routes>
  );
}
