window.rahkarObserve = (el, dotnet) => {
  if (!el) return;
  if (el._obs) return;
  const obs = new IntersectionObserver((entries) => {
    entries.forEach(e => {
      if (e.isIntersecting) dotnet.invokeMethodAsync('LoadMore');
    });
  }, { rootMargin: '200px' });
  obs.observe(el);
  el._obs = obs;
};
window.rahkarUnobserve = (el) => {
  if (el && el._obs) { el._obs.disconnect(); el._obs = null; }
};
