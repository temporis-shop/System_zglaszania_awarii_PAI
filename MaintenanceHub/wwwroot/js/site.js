// MAINTENANCE HUB – zachowania interfejsu (bez zależności poza Bootstrap)
(function () {
    'use strict';

    const body = document.body;

    // Menu boczne na tabletach i telefonach
    document.querySelectorAll('[data-sidebar-toggle]').forEach(btn =>
        btn.addEventListener('click', () => body.classList.toggle('sidebar-open')));
    document.querySelectorAll('[data-sidebar-close]').forEach(el =>
        el.addEventListener('click', () => body.classList.remove('sidebar-open')));
    document.addEventListener('keydown', e => {
        if (e.key === 'Escape') body.classList.remove('sidebar-open');
    });

    // Powiadomienia toast – automatyczne ukrywanie
    document.querySelectorAll('.toast-mh').forEach(toast => {
        const close = () => {
            toast.classList.add('is-hiding');
            setTimeout(() => toast.remove(), 300);
        };
        toast.querySelector('[data-toast-close]')?.addEventListener('click', close);
        setTimeout(close, 8000);
    });

    // Klikalne wiersze tabel
    document.querySelectorAll('tr[data-href]').forEach(row => {
        row.addEventListener('click', e => {
            if (e.target.closest('a, button, form, input, select, textarea, label')) return;
            window.location.href = row.dataset.href;
        });
    });

    // Filtry wysyłane automatycznie po zmianie
    document.querySelectorAll('[data-autosubmit]').forEach(el =>
        el.addEventListener('change', () => el.form && el.form.submit()));

    // Stan „ładowanie” przycisku po wysłaniu formularza
    document.querySelectorAll('form[data-loading]').forEach(form => {
        form.addEventListener('submit', e => {
            if (window.jQuery && typeof window.jQuery(form).valid === 'function' && !window.jQuery(form).valid()) return;
            if (!form.checkValidity()) return;
            const btn = e.submitter || form.querySelector('[type=submit]');
            if (!btn || btn.classList.contains('is-loading')) return;
            const text = btn.dataset.loadingText || 'Przetwarzanie...';
            btn.classList.add('is-loading');
            btn.innerHTML = '<span class="spinner-border spinner-border-sm" aria-hidden="true"></span> ' + text;
            // Wyłączenie po zbudowaniu danych formularza (zachowuje name/value przycisku)
            setTimeout(() => { btn.disabled = true; }, 0);
        });
    });

    // Wybór maszyny w formularzu zgłoszenia
    document.querySelectorAll('[data-machine-picker]').forEach(picker => {
        const select = picker.querySelector('[data-machine-select]');
        const name = picker.querySelector('[data-machine-name]');
        const place = picker.querySelector('[data-machine-place]');
        picker.querySelector('[data-machine-toggle]')?.addEventListener('click', () => {
            picker.classList.toggle('is-open');
            if (picker.classList.contains('is-open')) select?.focus();
        });
        select?.addEventListener('change', () => {
            const option = select.options[select.selectedIndex];
            if (!option || !option.value) return;
            const label = option.text.replace(/\s*\(Linia.*\)$/, '');
            name.textContent = label;
            const group = option.parentElement && option.parentElement.tagName === 'OPTGROUP' ? option.parentElement.label : '';
            const line = (option.text.match(/\((Linia [^)]+)\)/) || [])[1];
            place.textContent = [group.split(' • ').pop(), line].filter(Boolean).join(' • ');
            picker.classList.remove('is-open');
        });
    });

    // Podgląd zdjęć przed wysłaniem
    document.querySelectorAll('[data-photo-input]').forEach(input => {
        const container = input.closest('[data-photo-previews]');
        input.addEventListener('change', () => {
            container.querySelectorAll('.photo-preview').forEach(p => p.remove());
            Array.from(input.files || []).slice(0, 5).forEach(file => {
                const tile = document.createElement('div');
                tile.className = 'photo-preview';
                const img = document.createElement('img');
                img.alt = '';
                img.src = URL.createObjectURL(file);
                img.onload = () => URL.revokeObjectURL(img.src);
                const label = document.createElement('span');
                label.textContent = file.name;
                tile.append(img, label);
                container.append(tile);
            });
        });
    });

    // Protokół naprawy: automatyczne liczenie czasu naprawy (MTTR)
    document.querySelectorAll('[data-duration-group]').forEach(group => {
        const start = group.querySelector('[data-duration-start]');
        const end = group.querySelector('[data-duration-end]');
        const output = group.querySelector('[data-duration-output]');
        const update = () => {
            const a = start.value ? new Date(start.value) : null;
            const b = end.value ? new Date(end.value) : null;
            if (!a || !b || isNaN(a) || isNaN(b)) { output.value = '—'; return; }
            const minutes = Math.round((b - a) / 60000);
            if (minutes < 0) { output.value = 'błędny zakres'; return; }
            const h = Math.floor(minutes / 60), m = minutes % 60;
            output.value = h > 0 ? `${h} h ${m} min` : `${m} minut`;
        };
        start.addEventListener('input', update);
        end.addEventListener('input', update);
        update();
    });

    // Rola użytkownika: pokazywanie pól zależnych (stanowisko operatora, dyżur serwisanta)
    document.querySelectorAll('[data-role-select]').forEach(select => {
        const update = () => {
            document.querySelectorAll('[data-role-only]').forEach(el => {
                el.hidden = el.dataset.roleOnly !== select.value;
            });
        };
        select.addEventListener('change', update);
        update();
    });

    // Synchronizacja próbnika koloru z polem tekstowym
    document.querySelectorAll('[data-color-sync]').forEach(picker => {
        const target = document.querySelector(picker.dataset.colorSync);
        if (!target) return;
        picker.addEventListener('input', () => { target.value = picker.value.toUpperCase(); });
        target.addEventListener('input', () => {
            if (/^#[0-9a-f]{6}$/i.test(target.value)) picker.value = target.value;
        });
    });

    // Logowanie: szybkie uzupełnienie kont demonstracyjnych
    document.querySelectorAll('[data-demo-email]').forEach(btn => {
        btn.addEventListener('click', () => {
            const email = document.getElementById('Input_Email');
            const password = document.getElementById('Input_Password');
            if (email && password) {
                email.value = btn.dataset.demoEmail;
                password.value = btn.dataset.demoPassword;
                document.getElementById('login-submit')?.focus();
            }
        });
    });
})();
