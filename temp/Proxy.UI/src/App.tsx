import { BrowserRouter, Navigate, NavLink, Route, Routes } from 'react-router'
import AdminPage from './features/admin/AdminPage.tsx'
import McpsPage from './features/mcps/McpsPage.tsx'

function App() {
  return (
    <BrowserRouter>
      <header>
        <nav>
          <NavLink to="/mcps">MCPs</NavLink> | <NavLink to="/admin">Admin</NavLink>
        </nav>
      </header>
      <main>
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
