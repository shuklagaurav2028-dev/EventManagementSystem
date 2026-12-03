import { Navigate, Route, Routes } from 'react-router-dom'
import Layout from './components/Layout'
import { RequireAuth } from './components/Common'
import { ROLES } from './api'
import EventsPage from './pages/EventsPage'
import EventDetailsPage from './pages/EventDetailsPage'
import { LoginPage, RegisterPage, ForgotPasswordPage } from './pages/AuthPages'
import MyBookingsPage from './pages/MyBookingsPage'
import NotificationsPage from './pages/NotificationsPage'
import ProfilePage from './pages/ProfilePage'
import ManageEventsPage from './pages/ManageEventsPage'
import EventFormPage from './pages/EventFormPage'
import ParticipantsPage from './pages/ParticipantsPage'
import DashboardPage from './pages/DashboardPage'
import UsersPage from './pages/UsersPage'

const MANAGERS = [ROLES.admin, ROLES.organiser]

export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<EventsPage />} />
        <Route path="events/:id" element={<EventDetailsPage />} />
        <Route path="login" element={<LoginPage />} />
        <Route path="register" element={<RegisterPage />} />
        <Route path="forgot-password" element={<ForgotPasswordPage />} />

        <Route path="my-bookings" element={<RequireAuth><MyBookingsPage /></RequireAuth>} />
        <Route path="notifications" element={<RequireAuth><NotificationsPage /></RequireAuth>} />
        <Route path="profile" element={<RequireAuth><ProfilePage /></RequireAuth>} />

        <Route path="organiser/events" element={<RequireAuth roles={MANAGERS}><ManageEventsPage /></RequireAuth>} />
        <Route path="organiser/events/new" element={<RequireAuth roles={MANAGERS}><EventFormPage /></RequireAuth>} />
        <Route path="organiser/events/:id/edit" element={<RequireAuth roles={MANAGERS}><EventFormPage /></RequireAuth>} />
        <Route path="organiser/events/:id/participants" element={<RequireAuth roles={MANAGERS}><ParticipantsPage /></RequireAuth>} />
        <Route path="dashboard" element={<RequireAuth roles={MANAGERS}><DashboardPage /></RequireAuth>} />
        <Route path="admin/users" element={<RequireAuth roles={[ROLES.admin]}><UsersPage /></RequireAuth>} />

        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  )
}
