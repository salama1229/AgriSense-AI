const root = document.documentElement;
let dark = matchMedia('(prefers-color-scheme: dark)').matches;
try { dark = (localStorage.theme || (dark ? 'dark' : 'light')) === 'dark'; } catch {}
root.classList.toggle('dark', dark);
document.addEventListener('DOMContentLoaded', () => {
  const logo = document.querySelector('header nav > strong');
  if (logo) {
    logo.setAttribute('role', 'button');
    logo.tabIndex = 0;
    logo.title = root.lang === 'ar' ? 'تحديث الصفحة' : 'Refresh page';
    logo.setAttribute('aria-label', 'AgriSense AI · ' + logo.title);
    logo.style.cursor = 'pointer';
    logo.addEventListener('click', () => location.reload());
    logo.addEventListener('keydown', event => {
      if (event.key === 'Enter' || event.key === ' ') {
        event.preventDefault();
        logo.click();
      }
    });
  }
  document.querySelector('#theme').onclick = () => {
    const active = root.classList.toggle('dark');
    try { localStorage.theme = active ? 'dark' : 'light'; } catch {}
  };
});
