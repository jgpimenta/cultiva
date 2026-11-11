const header = document.getElementById('header');
const dropdown = document.getElementById('dropdown');
const dropdownBtn = document.getElementById('dropdownBtn');
const menuToggle = document.getElementById('menuToggle');
const mobileMenu = document.getElementById('mobileMenu');

// Esconde a faixa superior ao rolar para baixo
let lastY = 0;
window.addEventListener('scroll', () => {
  const y = window.scrollY;
  header.classList.toggle('scrolled', y > 60 && y > lastY);
  if (y <= 60) header.classList.remove('scrolled');
  lastY = y;
}, { passive: true });

// Dropdown "Quer ver mais?" (desktop)
dropdownBtn.addEventListener('click', (e) => {
  e.stopPropagation();
  const open = dropdown.classList.toggle('open');
  dropdownBtn.setAttribute('aria-expanded', open);
});

// Menu hambúrguer (mobile)
menuToggle.addEventListener('click', (e) => {
  e.stopPropagation();
  const open = mobileMenu.classList.toggle('open');
  menuToggle.setAttribute('aria-expanded', open);
});

// Fecha menus ao clicar fora
document.addEventListener('click', (e) => {
  if (!dropdown.contains(e.target)) {
    dropdown.classList.remove('open');
    dropdownBtn.setAttribute('aria-expanded', 'false');
  }
  if (!mobileMenu.contains(e.target) && e.target !== menuToggle) {
    mobileMenu.classList.remove('open');
    menuToggle.setAttribute('aria-expanded', 'false');
  }
});

// Fecha o menu mobile ao escolher um link
mobileMenu.querySelectorAll('a').forEach(a => a.addEventListener('click', () => {
  mobileMenu.classList.remove('open');
  menuToggle.setAttribute('aria-expanded', 'false');
}));