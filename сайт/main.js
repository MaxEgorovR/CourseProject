// ========== Универсальные функции ==========
function isLoggedIn() {
    return localStorage.getItem("userId") !== null;
}

function getUserId() {
    return localStorage.getItem("userId");
}

function logout() {
    localStorage.removeItem("userId");
    if (window.location.pathname.includes("userPage.html")) {
        window.location.href = "index.html";
    } else {
        location.reload();
    }
}

function updateAuthUI() {
    const authLink = document.querySelector('nav ul li a[href="authPage.html"]');
    if (!authLink) return;

    if (isLoggedIn()) {
        authLink.textContent = "Личный кабинет";
        authLink.href = "userPage.html";
        
        if (!document.querySelector('#logout-btn')) {
            const logoutBtn = document.createElement('a');
            logoutBtn.id = 'logout-btn';
            logoutBtn.textContent = 'Выйти';
            logoutBtn.href = '#';
            logoutBtn.classList.add('menu-btn');
            logoutBtn.addEventListener('click', (e) => {
                e.preventDefault();
                logout();
            });
            authLink.parentNode.insertAdjacentElement('afterend', logoutBtn);
        }
    } else {
        authLink.textContent = "Войти";
        authLink.href = "authPage.html";
        const logoutBtn = document.querySelector('#logout-btn');
        if (logoutBtn) logoutBtn.remove();
    }
}

// ========== Инициализация после загрузки DOM ==========
document.addEventListener('DOMContentLoaded', () => {
    // Если пользователь уже авторизован и пытается зайти на страницу входа
    if (window.location.pathname.includes('authPage.html') && isLoggedIn()) {
        window.location.href = 'userPage.html';
        return;
    }

    // Форма регистрации/входа (только на authPage.html)
    const loginForm = document.getElementById('login-form');
    if (loginForm) {
        loginForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const usernameValue = document.getElementById('username').value;
            const emailValue = document.getElementById('email').value;
            const passwordValue = document.getElementById('password').value;
            
            try {
                const res = await fetch('https://localhost:7265/register', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ 
                        username: usernameValue, 
                        email: emailValue, 
                        password: passwordValue 
                    })
                });
                if (!res.ok) {
                    if (res.status === 401) throw new Error("Неверный пароль");
                    throw new Error("Ошибка авторизации");
                }
                const data = await res.json();
                const authResult = document.getElementById('auth-result');
                const authResultStatus = document.getElementById('auth-result-status');
                if (authResult) {
                    authResult.textContent = `Добро пожаловать, ${data.username}`;
                    authResult.style.color = '#007bff';
                }
                if (authResultStatus) {
                    authResultStatus.textContent = `Статус: ${data.result}`;
                    authResultStatus.style.color = '#007bff';
                }
                localStorage.setItem("userId", data.userId);
                window.location.href = "userPage.html";
            } catch (error) {
                console.error("Ошибка входа: ", error);
                alert("Ошибка: " + error.message);
                const authResult = document.getElementById('auth-result');
                if (authResult) {
                    authResult.textContent = `Ошибка: ${error.message}`;
                    authResult.style.color = 'red';
                }
            }
        });
    }

    // Форма заявки (только на index.html)
    const applicationForm = document.querySelector('#application form');
    if (applicationForm) {
        applicationForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const name = document.getElementById('name').value;
            const phone = document.getElementById('phone').value;
            const email = document.getElementById('email').value;
            const comment = document.getElementById('comment').value;
            const userId = getUserId(); // может быть null, если не авторизован
            const formData = { name, phone, email, comment, userId: userId || 0 };
            try {
                const response = await fetch('https://localhost:7265/application', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify(formData)
                });
                if (!response.ok) throw new Error(`Ошибка HTTP: ${response.status}`);
                const result = await response.json();
                console.log('Успешно отправлено:', result);
                alert('Спасибо! Ваша заявка отправлена.');
                applicationForm.reset();
            } catch (error) {
                console.error('Ошибка при отправке:', error);
                alert('Произошла ошибка. Попробуйте позже.');
            }
        });
    }

    // Калькулятор (только на index.html)
    const calcForm = document.getElementById('calc-form');
    const calcResult = document.getElementById('calc-result');
    const calcResultHistory = document.getElementById('calc-result-history');
    if (calcForm) {
        calcForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const num1 = parseFloat(document.getElementById('num1').value);
            const num2 = parseFloat(document.getElementById('num2').value);
            const operation = document.getElementById('operation').value;
            const userId = getUserId() || -1;
            try {
                const response = await fetch('https://localhost:7265/calculate', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ num1, num2, operation, userId })
                });
                if (!response.ok) {
                    const errorText = await response.text();
                    throw new Error(errorText);
                }
                const data = await response.json();
                if (calcResult) calcResult.textContent = `Результат: ${data.result}`;
                if (calcResultHistory) calcResultHistory.textContent = `История: ${data.history}`;
            } catch (error) {
                console.error('Ошибка калькулятора:', error);
                if (calcResult) calcResult.textContent = `Ошибка: ${error.message}`;
            }
        });
    }

    // Обновляем интерфейс после загрузки DOM
    updateAuthUI();
});