import { BrowserRouter, Navigate, Route, Routes } from 'react-router'
import AppHeader from './components/AppHeader.tsx'
import AdminPage from './features/admin/AdminPage.tsx'
import McpsPage from './features/mcps/McpsPage.tsx'

function App() {
  return (
    <BrowserRouter>
      <AppHeader />
      <main className="page">
        <Routes>
          <Route path="/" element={<Navigate to="/mcps" replace />} />
          <Route path="/mcps" element={<McpsPage />} />
          <Route path="/admin" element={<AdminPage />} />
        </Routes>
      </main>
    </BrowserRouter>
  )
}

export default App
