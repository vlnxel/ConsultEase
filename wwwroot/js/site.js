// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

(function () {
    const SUCCESS_DISMISS_MS = 5500;
    const DISMISS_DURATION_MS = 420;

    function animateAndRemoveAlert(alertEl) {
        if (!alertEl || !alertEl.isConnected || alertEl.dataset.dismissing === "true") return;
        alertEl.dataset.dismissing = "true";

        if (window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
            alertEl.remove();
            return;
        }

        const currentHeight = alertEl.getBoundingClientRect().height;
        alertEl.style.maxHeight = `${currentHeight}px`;

        let cleanedUp = false;
        const finishRemove = () => {
            if (cleanedUp) return;
            cleanedUp = true;
            if (alertEl.isConnected) {
                alertEl.remove();
            }
        };

        alertEl.addEventListener("transitionend", (event) => {
            if (event.target === alertEl && event.propertyName === "opacity") {
                window.setTimeout(finishRemove, 360);
            }
        });

        window.requestAnimationFrame(() => {
            window.requestAnimationFrame(() => {
                if (!alertEl.isConnected) return;
                alertEl.classList.remove("show");
                alertEl.classList.add("alert-dismissing");
            });
        });

        window.setTimeout(finishRemove, SUCCESS_DISMISS_MS + DISMISS_DURATION_MS);
    }

    function scheduleAutoDismiss(alertEl) {
        if (!alertEl || alertEl.dataset.autoDismissBound === "true") return;
        alertEl.dataset.autoDismissBound = "true";

        let timerId = null;

        const startTimer = () => {
            if (timerId !== null || !alertEl.isConnected || alertEl.dataset.dismissing === "true") return;
            timerId = window.setTimeout(() => {
                timerId = null;
                animateAndRemoveAlert(alertEl);
            }, SUCCESS_DISMISS_MS);
        };

        const clearTimer = () => {
            if (timerId !== null) {
                window.clearTimeout(timerId);
                timerId = null;
            }
        };

        alertEl.addEventListener("mouseenter", clearTimer);
        alertEl.addEventListener("mouseleave", startTimer);
        alertEl.addEventListener("focusin", clearTimer);
        alertEl.addEventListener("focusout", startTimer);
        alertEl.addEventListener("closed.bs.alert", clearTimer, { once: true });

        startTimer();
    }

    function initAutoDismissAlerts() {
        document.querySelectorAll(".alert.alert-success").forEach(scheduleAutoDismiss);
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initAutoDismissAlerts, { once: true });
    } else {
        initAutoDismissAlerts();
    }
})();
