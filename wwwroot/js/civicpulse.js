/**
 * CivicPulse — Platform Utilities and Interactions
 */

document.addEventListener('DOMContentLoaded', () => {
    // 1. Mobile Sidebar Toggle
    const sidebarToggleBtn = document.getElementById('cpSidebarToggle');
    const sidebar = document.getElementById('cpSidebar');
    const sidebarBackdrop = document.getElementById('cpSidebarBackdrop');

    if (sidebarToggleBtn && sidebar) {
        sidebarToggleBtn.addEventListener('click', () => {
            sidebar.classList.toggle('show');
            if (sidebarBackdrop) {
                sidebarBackdrop.classList.toggle('show');
            }
        });
    }

    if (sidebarBackdrop && sidebar) {
        sidebarBackdrop.addEventListener('click', () => {
            sidebar.classList.remove('show');
            sidebarBackdrop.classList.remove('show');
        });
    }

    // 2. Auto-fade alert banners after 6 seconds
    const alerts = document.querySelectorAll('.alert-dismissible');
    alerts.forEach(alert => {
        setTimeout(() => {
            alert.classList.add('fade');
            setTimeout(() => alert.remove(), 300);
        }, 6000);
    });

    // 3. Quick-fill demo account login buttons
    const demoButtons = document.querySelectorAll('[data-demo-role]');
    demoButtons.forEach(btn => {
        btn.addEventListener('click', (e) => {
            e.preventDefault();
            const role = btn.getAttribute('data-demo-role');
            const emailInput = document.getElementById('Email');
            const passwordInput = document.getElementById('Password');

            if (!emailInput || !passwordInput) return;

            if (role === 'admin') {
                emailInput.value = 'admin@civicpulse.org';
                passwordInput.value = 'Admin@123';
            } else if (role === 'staff') {
                emailInput.value = 'staff@civicpulse.org';
                passwordInput.value = 'Staff@123';
            } else if (role === 'citizen') {
                emailInput.value = 'citizen@civicpulse.org';
                passwordInput.value = 'Citizen@123';
            }
        });
    });
});
