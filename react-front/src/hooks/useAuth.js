import { useEffect, useState } from 'react';
import { getCurrentUser, isAuthenticated } from '../api/auth';

export const useAuth = () => {
    const [user, setUser] = useState(null);
    const [loading, setLoading] = useState(true);
    const [isAuth, setIsAuth] = useState(false);

    useEffect(() => {
        const checkAuth = () => {
            const authenticated = isAuthenticated();
            setIsAuth(authenticated);
            if (authenticated) {
                setUser(getCurrentUser());
            }
            setLoading(false);
        };

        checkAuth();


        const handleStorageChange = () => {
            checkAuth();
        };

        window.addEventListener('storage', handleStorageChange);
        return () => window.removeEventListener('storage', handleStorageChange);
    }, []);

    return { user, loading, isAuth };
};