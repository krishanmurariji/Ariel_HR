import { Component } from '@angular/core';

@Component({
  selector: 'abp-footer',
  template: `
    <div class="lpx-footbar-container">
      <div class="lpx-footbar">
        <div class="lpx-footbar-copyright">
          <span>{{ currentYear }}© </span>
          <a href="https://www.arielsoftwares.com/" target="_blank">Ariel Software Solutions Pvt. Ltd.</a>
        </div>
        <div class="lpx-footbar-solo-links">
          <a href="https://www.arielsoftwares.com/about-ariel-software-solutions/" target="_blank">About</a>
          <a href="https://www.arielsoftwares.com/privacy-policy/">Privacy</a>
          <a href="https://www.arielsoftwares.com/contact-us/">Contact</a>
        </div>
      </div>
    </div>
  `,
})
export class FooterComponent {
  currentYear = new Date().getFullYear();
}
