export const loginUser = async (login, password) => {

    return new Promise((resolve, reject) => {
        setTimeout(() => {
            if (login && password) {
                localStorage.setItem('token', 'fake-jwt-token');
                localStorage.setItem('user', JSON.stringify({ login }));
                resolve({ token: 'fake-jwt-token', user: { login } });
            } else {
                reject(new Error('Неверные данные'));
            }
        }, 500);
    });
};

export const registerUser = async (login, password) => {
    return new Promise((resolve, reject) => {
        setTimeout(() => {
            if (login && password) {
                resolve({ message: 'Регистрация успешна' });
            } else {
                reject(new Error('Ошибка регистрации'));
            }
        }, 500);
    });
};