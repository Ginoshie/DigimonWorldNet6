// The check that a visitor is not a bot: Turnstile of Cloudflare. Only loaded when the form opens.
window.captcha = {
    async show(element) {
        try {
            this.loading ??= new Promise((resolve, reject) => {
                const script = document.createElement('script');
                window.captchaLoaded = resolve;
                script.onerror = reject;
                script.src = 'https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit&onload=captchaLoaded';
                document.head.append(script);
            });
            await this.loading;
        } catch {
            // Try again when the form opens the next time.
            this.loading = undefined;
            return false;
        }

        // The visitor can have closed the form in the meantime.
        if (element.isConnected) {
            this.id = turnstile.render(element, {
                // Not a secret, and it only works on the address of the site.
                sitekey: '0x4AAAAAAHEcO6aAIju0097V',
                theme: 'dark',
                // Hidden, unless Cloudflare wants the visitor to do something.
                appearance: 'interaction-only',
                size: element.clientWidth < 300 ? 'compact' : 'normal'
            });
        }

        return true;
    },

    // Empty when the check is not done after five seconds. It can be used once.
    async takeAnswer() {
        let answer = turnstile.getResponse(this.id);

        for (let i = 0; !answer && i < 20; i++) {
            await new Promise(resolve => setTimeout(resolve, 250));
            answer = turnstile.getResponse(this.id);
        }

        if (answer) {
            turnstile.reset(this.id);
        }

        return answer;
    }
};