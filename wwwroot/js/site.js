/* Fundwise - global behaviour (jQuery) */
(function ($) {
    'use strict';

    // ------------------------------------------------------------------ helpers
    // Small alert at the top of the page (used by AJAX callbacks)
    window.fwAlert = function (message, type) {
        var $a = $('<div class="alert alert-' + (type || 'info') + ' py-2" role="alert"></div>').text(message);
        $('#alertHost').empty().append($a);
        window.scrollTo({ top: 0, behavior: 'smooth' });
        setTimeout(function () { $a.fadeOut('slow', function () { $a.remove(); }); }, 5000);
    };

    // Generic confirmation card: fwConfirm(message, onYes, onCancel, title)
    window.fwConfirm = function (message, onYes, onCancel, title) {
        var el = document.getElementById('actionConfirm');
        var modal = bootstrap.Modal.getOrCreateInstance(el);
        var confirmed = false;

        $('#actionConfirmTitle').text(title || 'Please confirm');
        $('#actionConfirmText').text(message);
        $('#actionConfirmYes').off('click').on('click', function () {
            confirmed = true;
            modal.hide();
            if (onYes) onYes();
        });
        $(el).off('hidden.bs.modal').on('hidden.bs.modal', function () {
            if (!confirmed && onCancel) onCancel();
        });
        modal.show();
    };

    // ------------------------------------------------------------------ transaction forms (AJAX)
    function clearErrors($form) {
        $form.find('.is-invalid').removeClass('is-invalid');
        $form.find('.invalid-feedback').text('');
        $('#formAlert').addClass('d-none').text('');
    }

    function showErrors($form, r) {
        var shown = false;
        if (r.errors) {
            $.each(r.errors, function (field, message) {
                var $input = $form.find('[name="' + field + '"]');
                if ($input.length) {
                    $input.addClass('is-invalid');
                    $input.siblings('.invalid-feedback').text(message);
                    shown = true;
                }
            });
        }
        if (r.message || !shown) {
            $('#formAlert').removeClass('d-none').text(r.message || 'Please check the highlighted fields.');
        }
    }

    function sendTxn($form) {
        var $btn = $form.find('button[type="submit"]').prop('disabled', true);
        var data = $form.serialize();
        $form.find('[name="Confirmed"]').val('false');   // a confirmation only applies to one request

        $.post($form.data('url'), data)
            .done(function (r) {
                if (r.requiresConfirm) {
                    fwConfirm(r.message, function () {
                        $form.find('[name="Confirmed"]').val('true');
                        sendTxn($form);
                    }, function () { $btn.prop('disabled', false); }, 'Over budget');
                    return;
                }
                if (r.success) {
                    $form.addClass('d-none');
                    $('.avail-pill, .avail-hint').addClass('d-none');
                    $('#successText').text(r.message);
                    $('#successCard').removeClass('d-none').hide().fadeIn('fast');
                    return;
                }
                $btn.prop('disabled', false);
                showErrors($form, r);
            })
            .fail(function () {
                $btn.prop('disabled', false);
                $('#formAlert').removeClass('d-none').text('Something went wrong. Please try again.');
            });
    }

    // ------------------------------------------------------------------ ready
    $(document).ready(function () {

        // antiforgery token on every AJAX request
        var token = $('meta[name="csrf-token"]').attr('content');
        if (token) { $.ajaxSetup({ headers: { 'RequestVerificationToken': token } }); }

        // show / hide password (eye icon on the right of the field)
        $(document).on('click', '.js-toggle-password', function () {
            var $input = $($(this).data('target'));
            var reveal = $input.attr('type') === 'password';
            $input.attr('type', reveal ? 'text' : 'password');
            $(this).find('i').toggleClass('bi-eye', !reveal).toggleClass('bi-eye-slash', reveal);
        });

        // show / hide balance (**** <-> Rs ...)
        $(document).on('click', '.js-balance-toggle', function () {
            var $amount = $(this).closest('.balance-card').find('.balance-amount');
            var hidden = $amount.text().trim() === '****';
            $amount.text(hidden ? $amount.data('value') : '****');
            $(this).find('i').toggleClass('bi-eye', !hidden).toggleClass('bi-eye-slash', hidden);
        });

        // logout: power icon and profile button both open the confirmation card
        $(document).on('click', '.js-logout', function () {
            bootstrap.Modal.getOrCreateInstance(document.getElementById('logoutModal')).show();
        });
        $('#logoutYes').on('click', function () {
            document.getElementById('logoutForm').submit();
        });

        // digits-only fields (CNIC, account number, mobile, consumer number ...)
        $(document).on('input', '.js-digits', function () {
            var clean = this.value.replace(/\D/g, '');
            if (this.value !== clean) this.value = clean;
        });

        // quick amount chips
        $(document).on('click', '.js-quick', function () {
            $('#Amount').val($(this).data('amount')).trigger('focus');
        });

        // SignalR: receive transaction notifications for the signed-in user.
        if (window.signalR && $('body').attr('data-authenticated') === 'true') {
            var notificationConnection = new signalR.HubConnectionBuilder()
                .withUrl('/hubs/notifications')
                .withAutomaticReconnect()
                .build();

            notificationConnection.on('ReceiveNotification', function (notification) {
                var title = $('<div class="fw-semibold"></div>').text(notification.title || 'Notification');
                var message = $('<div class="small"></div>').text(notification.message || 'You have an update.');
                var toast = $('<div class="toast show mb-2" role="status"></div>')
                    .append($('<div class="toast-body"></div>').append(title, message));
                $('#notificationHost').append(toast);
                window.setTimeout(function () { toast.fadeOut(250, function () { $(this).remove(); }); }, 5000);
            });

            notificationConnection.start().catch(function (error) {
                console.warn('Live notifications are unavailable:', error);
            });
        }

        // Send / Receive / Pay Bill / Top Up
        var $txnForm = $('#txnForm');
        if ($txnForm.length) {
            $txnForm.on('submit', function (e) {
                e.preventDefault();
                clearErrors($txnForm);
                if (!this.checkValidity()) { this.reportValidity(); return; }
                sendTxn($txnForm);
            });
        }
    });
})(jQuery);
