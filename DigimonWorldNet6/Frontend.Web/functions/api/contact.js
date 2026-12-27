// The only server code of the site, at /api/contact on Cloudflare: checks that a visitor is not a bot and mails the message with Resend.
// Both keys are secrets of the Pages project. The address and the subject are fixed, so nobody can use this to send mail to somebody else.
const ADDRESS = 'ginoshie@gmail.com';

// All fields at their longest, encoded, with room for the answer of the check.
const MAXIMUM_SIZE = 64 * 1024;

export async function onRequestPost({ request, env }) {
    if (!env.TURNSTILE_SECRET_KEY || !env.RESEND_API_KEY) {
        return answer(500);
    }

    // Without a length the size is not known before reading everything.
    const size = Number(request.headers.get('Content-Length'));

    if (!size || size > MAXIMUM_SIZE) {
        return answer(413);
    }

    let form;

    try {
        form = await request.formData();
    } catch {
        return answer(400);
    }

    // The form has the same limits and the same pattern for the address, but a bot does not need the form.
    const name = read(form, 'name', 100);
    const email = read(form, 'email', 200);
    const message = read(form, 'message', 5000);
    const check = read(form, 'check', 2048);

    if (name === null || email === null || !message || !check || (email && !/^[^\s@,;<>]+@[^\s@,;<>]+\.[^\s@,;<>]+$/.test(email))) {
        return answer(400);
    }

    if (!await isHuman(check, request.headers.get('CF-Connecting-IP'), env.TURNSTILE_SECRET_KEY)) {
        return answer(403);
    }

    // Only plain text, so nothing in a message can become a link with another name, an image or a script.
    const response = await fetch('https://api.resend.com/emails', {
        method: 'POST',
        headers: { Authorization: `Bearer ${env.RESEND_API_KEY}`, 'Content-Type': 'application/json' },
        body: JSON.stringify({
            // The address Resend gives to everybody without a domain. It can only send to the owner of the Resend account.
            from: 'DW1 Tool <onboarding@resend.dev>',
            to: [ADDRESS],
            subject: 'Message from the DW1 Tool website',
            text: `Name: ${name || '-'}\nE-mail: ${email || '-'}\n\n${message}`,
            ...(email && { reply_to: email })
        })
    });

    return answer(response.ok ? 204 : 502);
}

// Null when it is not a text or too long.
function read(form, name, maximumLength) {
    const value = form.get(name) ?? '';

    return typeof value === 'string' && value.length <= maximumLength ? value.trim() : null;
}

// Every check can be used once, and only for five minutes. Cloudflare keeps track of that.
async function isHuman(check, address, secret) {
    const response = await fetch('https://challenges.cloudflare.com/turnstile/v0/siteverify', {
        method: 'POST',
        body: new URLSearchParams({ secret, response: check, ...(address && { remoteip: address }) })
    });

    return response.ok && (await response.json()).success === true;
}

function answer(status) {
    return new Response(null, { status, headers: { 'Cache-Control': 'no-store' } });
}