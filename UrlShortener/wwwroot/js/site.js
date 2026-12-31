(() => {
    'use strict';

    const toast = document.getElementById('toast');
    let toastTimer = null;

    function showToast(message) {
        if (!toast) {
            return;
        }
        toast.textContent = message;
        toast.hidden = false;
        if (toastTimer) {
            clearTimeout(toastTimer);
        }
        toastTimer = setTimeout(() => {
            toast.hidden = true;
        }, 2200);
    }

    async function copyText(text) {
        if (navigator.clipboard && window.isSecureContext) {
            await navigator.clipboard.writeText(text);
            return true;
        }
        const textarea = document.createElement('textarea');
        textarea.value = text;
        textarea.setAttribute('readonly', '');
        textarea.style.position = 'fixed';
        textarea.style.left = '-9999px';
        document.body.appendChild(textarea);
        textarea.select();
        let ok = false;
        try {
            ok = document.execCommand('copy');
        } finally {
            document.body.removeChild(textarea);
        }
        if (!ok) {
            throw new Error('Clipboard copy failed');
        }
        return true;
    }

    function isValidHttpUrl(value) {
        const trimmed = value.trim();
        if (!trimmed) {
            return false;
        }
        try {
            const parsed = new URL(trimmed);
            return (parsed.protocol === 'http:' || parsed.protocol === 'https:') && Boolean(parsed.hostname);
        } catch {
            return false;
        }
    }

    // Copy buttons (result card + recent links table)
    document.querySelectorAll('[data-copy-url]').forEach((btn) => {
        const label = btn.querySelector('[data-copy-label]');
        const copyIcon = btn.querySelector('[data-icon-copy]');
        const checkIcon = btn.querySelector('[data-icon-check]');
        let resetTimer = null;

        btn.addEventListener('click', async () => {
            const value = btn.getAttribute('data-copy-url');
            if (!value) {
                return;
            }
            try {
                await copyText(value);
                btn.classList.add('is-copied');
                if (label) {
                    label.textContent = 'Copied';
                }
                if (copyIcon) {
                    copyIcon.hidden = true;
                }
                if (checkIcon) {
                    checkIcon.hidden = false;
                }
                showToast('Copied to clipboard');
                if (resetTimer) {
                    clearTimeout(resetTimer);
                }
                resetTimer = setTimeout(() => {
                    btn.classList.remove('is-copied');
                    if (label) {
                        label.textContent = 'Copy';
                    }
                    if (copyIcon) {
                        copyIcon.hidden = false;
                    }
                    if (checkIcon) {
                        checkIcon.hidden = true;
                    }
                }, 1800);
            } catch {
                showToast('Copy failed. Select the link manually.');
            }
        });
    });

    // URL input enhancements (clear button + inline validation hint)
    document.querySelectorAll('[data-url-form]').forEach((form) => {
        const input = form.querySelector('[data-url-input]');
        const clearBtn = form.querySelector('[data-clear-url]');
        const errorEl = form.querySelector('[data-client-url-error]');
        if (!input) {
            return;
        }

        const setClientError = (message) => {
            if (!errorEl) {
                return;
            }
            if (message) {
                errorEl.textContent = message;
                errorEl.hidden = false;
                input.classList.add('is-invalid');
                input.setAttribute('aria-invalid', 'true');
            } else {
                errorEl.textContent = '';
                errorEl.hidden = true;
                input.classList.remove('is-invalid');
                input.removeAttribute('aria-invalid');
            }
        };

        const syncClear = () => {
            if (clearBtn) {
                clearBtn.hidden = input.value.length === 0;
            }
        };

        input.addEventListener('input', () => {
            syncClear();
            if (!input.value.trim() || isValidHttpUrl(input.value)) {
                setClientError('');
            }
        });

        input.addEventListener('blur', () => {
            if (input.value.trim() && !isValidHttpUrl(input.value)) {
                setClientError('Please enter a valid http:// or https:// URL.');
            }
        });

        if (clearBtn) {
            clearBtn.addEventListener('click', () => {
                input.value = '';
                syncClear();
                setClientError('');
                input.focus();
            });
        }

        form.addEventListener('submit', (event) => {
            const value = input.value.trim();
            if (!value) {
                event.preventDefault();
                setClientError('Paste a destination URL to shorten.');
                input.focus();
                return;
            }
            if (!isValidHttpUrl(value)) {
                event.preventDefault();
                setClientError('Please enter a valid http:// or https:// URL.');
                input.focus();
            }
        });

        syncClear();
    });
})();
