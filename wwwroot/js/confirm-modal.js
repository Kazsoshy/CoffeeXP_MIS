/**
 * Reusable confirmation modal — single instance, triggered by data-confirm-* on buttons.
 * Prevents double submit, supports destructive (no ESC/backdrop close), focus trap, ARIA.
 */
(function () {
    'use strict';

    var modal = document.getElementById('appConfirmModal');
    var backdrop = document.getElementById('appConfirmModalBackdrop');
    var dialog = document.getElementById('appConfirmModalDialog');
    var titleEl = document.getElementById('appConfirmModalTitle');
    var descriptionEl = document.getElementById('appConfirmModalDescription');
    var closeBtn = document.getElementById('appConfirmModalClose');
    var cancelBtn = document.getElementById('appConfirmModalCancel');
    var confirmBtn = document.getElementById('appConfirmModalConfirm');
    var confirmBtnText = confirmBtn && confirmBtn.querySelector('.confirm-modal-btn-text');
    var spinner = confirmBtn && confirmBtn.querySelector('.confirm-modal-spinner');

    var focusableSelector = 'button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])';
    var previousActiveElement = null;
    var isDestructive = false;

    if (!modal || !confirmBtn) return;

    function getFocusableElements() {
        return dialog ? Array.prototype.slice.call(dialog.querySelectorAll(focusableSelector)) : [];
    }

    function trapFocus(e) {
        var focusable = getFocusableElements();
        if (focusable.length === 0) return;
        var first = focusable[0];
        var last = focusable[focusable.length - 1];
        if (e.key === 'Tab') {
            if (e.shiftKey) {
                if (document.activeElement === first) {
                    e.preventDefault();
                    last.focus();
                }
            } else {
                if (document.activeElement === last) {
                    e.preventDefault();
                    first.focus();
                }
            }
        }
    }

    function open(options) {
        var title = options.title || 'Confirm';
        var description = options.description || '';
        var formId = options.formId || '';
        var submitText = options.submitText || 'Confirm';
        isDestructive = options.destructive === true || options.destructive === 'true';

        titleEl.textContent = title;
        descriptionEl.textContent = description;
        if (confirmBtnText) confirmBtnText.textContent = submitText;

        confirmBtn.classList.toggle('confirm-modal-btn-destructive', isDestructive);
        confirmBtn.dataset.confirmFormId = formId;
        modal.classList.remove('is-loading');
        confirmBtn.disabled = false;

        modal.setAttribute('aria-hidden', 'false');
        modal.classList.add('is-open');
        previousActiveElement = document.activeElement;
        dialog.addEventListener('keydown', trapFocus);
        setTimeout(function () { confirmBtn.focus(); }, 50);
    }

    function close(allowForDestructive) {
        if (!modal.classList.contains('is-open')) return;
        if (isDestructive && !allowForDestructive) return;
        modal.classList.remove('is-open');
        modal.setAttribute('aria-hidden', 'true');
        dialog.removeEventListener('keydown', trapFocus);
        if (previousActiveElement && previousActiveElement.focus) {
            previousActiveElement.focus();
        }
    }

    function doConfirm() {
        var formId = confirmBtn.dataset.confirmFormId;
        if (!formId) return;
        var form = document.getElementById(formId);
        if (!form) return;
        confirmBtn.disabled = true;
        modal.classList.add('is-loading');
        form.submit();
    }

    function handleBackdropClick(e) {
        if (e.target !== backdrop) return;
        close();
    }

    function handleKeydown(e) {
        if (e.key === 'Escape') {
            close();
        }
    }

    backdrop.addEventListener('click', function (e) { handleBackdropClick(e); });
    if (closeBtn) closeBtn.addEventListener('click', function () { close(true); });
    if (cancelBtn) cancelBtn.addEventListener('click', function () { close(true); });
    confirmBtn.addEventListener('click', doConfirm);
    modal.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') handleKeydown(e);
    });

    document.addEventListener('click', function (e) {
        var trigger = e.target && e.target.closest && e.target.closest('[data-confirm-modal]');
        if (!trigger) return;
        e.preventDefault();
        var formId = trigger.getAttribute('data-confirm-form') || '';
        open({
            title: trigger.getAttribute('data-confirm-title') || 'Confirm',
            description: trigger.getAttribute('data-confirm-description') || '',
            formId: formId,
            submitText: trigger.getAttribute('data-confirm-submit-text') || 'Confirm',
            destructive: trigger.getAttribute('data-confirm-destructive')
        });
    });
})();
