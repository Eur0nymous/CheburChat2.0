import { useState } from 'react';
import { loginUser, registerUser } from '../api/auth';
import './Auth.css';

function Auth() {
    const [isLogin, setIsLogin] = useState(true);
    const [formData, setFormData] = useState({
        login: '',
        password: '',
        confirmPassword: ''
    });
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState('');

    const handleInputChange = (e) => {
        setFormData({
            ...formData,
            [e.target.name]: e.target.value
        });
        setError('');
    };

    const handleSubmit = async (e) => {
        e.preventDefault();

        if (!formData.login || !formData.password) {
            setError('Заполни все поля, не тупи');
            return;
        }

        if (!isLogin && formData.password !== formData.confirmPassword) {
            setError('Пароли не совпадают, соберись');
            return;
        }

        setLoading(true);
        setError('');

        try {
            if (isLogin) {
                await loginUser(formData.login, formData.password);
                window.location.href = '/dashboard';
            } else {
                await registerUser(formData.login, formData.password);
                setError('✅ Регистрация успешна! Теперь войди.');
                setIsLogin(true);
                setFormData({ login: '', password: '', confirmPassword: '' });
            }
        } catch (err) {
            setError(err.message || 'Ошибка сервера. Попробуй еще раз.');
        } finally {
            setLoading(false);
        }
    };

    return (
        <div className="auth-container">
            <div className="auth-box">
                <div className="corner"></div>
                <div className="auth-header">
                    <div className="cyber-text">
                        <span className="glitch" data-text={isLogin ? 'ВХОД' : 'РЕГИСТРАЦИЯ'}>
                            {isLogin ? 'ВХОД' : 'РЕГИСТРАЦИЯ'}
                        </span>
                    </div>
                    <p className="sub-text">
                        {isLogin ? 'Это не для всех. Смирись.' : 'Вступай в клуб избранных'}
                    </p>
                </div>

                <form onSubmit={handleSubmit} className="auth-form">
                    <div className="input-group">
                        <input
                            type="text"
                            name="login"
                            placeholder="Логин"
                            value={formData.login}
                            onChange={handleInputChange}
                            className={error && !formData.login ? 'error' : ''}
                            disabled={loading}
                            autoComplete="username"
                        />
                    </div>

                    <div className="input-group">
                        <input
                            type="password"
                            name="password"
                            placeholder="Пароль"
                            value={formData.password}
                            onChange={handleInputChange}
                            className={error && !formData.password ? 'error' : ''}
                            disabled={loading}
                            autoComplete={isLogin ? 'current-password' : 'new-password'}
                        />
                    </div>

                    {!isLogin && (
                        <div className="input-group">
                            <input
                                type="password"
                                name="confirmPassword"
                                placeholder="Подтверди пароль"
                                value={formData.confirmPassword}
                                onChange={handleInputChange}
                                disabled={loading}
                                autoComplete="new-password"
                            />
                        </div>
                    )}

                    {error && <div className="error-message">{error}</div>}

                    <button
                        type="submit"
                        className="submit-btn"
                        disabled={loading}
                    >
                        {loading ? '...' : isLogin ? '➡️ ВОЙТИ' : '🔰 ЗАРЕГИСТРИРОВАТЬСЯ'}
                    </button>

                    <div className="switch-mode">
                        <span>
                            {isLogin ? 'Нет аккаунта?' : 'Уже есть аккаунт?'}
                        </span>
                        <button
                            type="button"
                            onClick={() => {
                                setIsLogin(!isLogin);
                                setFormData({ login: '', password: '', confirmPassword: '' });
                                setError('');
                            }}
                            className="switch-btn"
                            disabled={loading}
                        >
                            {isLogin ? 'Зарегистрируйся' : 'Войди'}
                        </button>
                    </div>
                </form>
            </div>
        </div>
    );
}

export default Auth;