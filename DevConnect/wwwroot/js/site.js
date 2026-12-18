// Like / bookmark buttons: <button data-toggle-url="/Interactions/LikePost/5" data-kind="like">
(function () {
    function token() {
        var el = document.querySelector('#af-form input[name="__RequestVerificationToken"]');
        return el ? el.value : '';
    }

    document.querySelectorAll('[data-toggle-url]').forEach(function (btn) {
        btn.addEventListener('click', async function () {
            if (btn.dataset.auth !== 'true') {
                window.location.href = '/Identity/Account/Login?returnUrl=' +
                    encodeURIComponent(window.location.pathname + window.location.search);
                return;
            }
            btn.disabled = true;
            try {
                var res = await fetch(btn.dataset.toggleUrl, {
                    method: 'POST',
                    headers: { 'RequestVerificationToken': token() }
                });
                if (!res.ok) throw new Error('Request failed');
                var data = await res.json();

                if (btn.dataset.kind === 'like') {
                    btn.classList.toggle('active', data.liked);
                    btn.querySelector('.count').textContent = data.count;
                } else {
                    btn.classList.toggle('active', data.bookmarked);
                    btn.querySelector('.label').textContent = data.bookmarked ? 'Saved' : 'Save';
                }
            } catch (e) {
                alert('Something went wrong. Please try again.');
            } finally {
                btn.disabled = false;
            }
        });
    });
})();
