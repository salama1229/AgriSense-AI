const resend = document.querySelector('[data-until]');
if (resend) {
  const label = resend.textContent;
  function tick() {
    const seconds = Math.ceil((Number(resend.dataset.until) - Date.now()) / 1000);
    resend.disabled = seconds > 0;
    resend.textContent = seconds > 0 ? label + ' (' + seconds + ')' : label;
    if (seconds > 0) setTimeout(tick, 1000);
  }
  tick();
}
