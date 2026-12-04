// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
const menuToggle = document.getElementById("menuToggle");
const sidebar = document.getElementById("sidebar");

menuToggle?.addEventListener("click", (event) => {
    event.stopPropagation();
    sidebar?.classList.toggle("open");
});

document.addEventListener("click", (event) => {
    if (
        sidebar?.classList.contains("open") &&
        !sidebar.contains(event.target) &&
        !menuToggle?.contains(event.target)
    ) {
        sidebar.classList.remove("open");
    }
});