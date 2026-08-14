import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import Auth from './components/Auth';
import { useAuth } from './hooks/useAuth';
import { logoutUser } from './api/auth';
import './App.css';

function Dashboard() {
    const { user } = useAuth();

    return (
        <div className="dashboard">
            <h1>🚀 ДОБРО ПОЖАЛОВАТЬ</h1>
            <p>{user?.login || 'Аноним'}, ты в системе</p>
            <button onClick={logoutUser} className="logout-btn">
                ВЫЙТИ
            </button>
        </div>
    );
}

function ProtectedRoute({ children }) {
    const { isAuth, loading } = useAuth();

    if (loading) {
        return <div className="auth-container" style={{ background: '#0a0a0a', color: '#00ffff', display: 'flex', justifyContent: 'center', alignItems: 'center', minHeight: '100vh', fontFamily: 'Courier New' }}>Загрузка...</div>;
    }

    return isAuth ? children : <Navigate to="/login" replace />;
}

function App() {
    return (
        <BrowserRouter>
            <div className="App">
                <Routes>
                    <Route path="/login" element={<Auth />} />
                    <Route path="/dashboard" element={
                        <ProtectedRoute>
                            <Dashboard />
                        </ProtectedRoute>
                    } />
                    <Route path="/" element={<Navigate to="/login" replace />} />
                    <Route path="*" element={<Navigate to="/login" replace />} />
                </Routes>
            </div>
        </BrowserRouter>
    );
}

export default App;