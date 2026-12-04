import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { LojaPage } from "@/routes/loja";
import { PRODUCTS } from "@/lib/site";

describe("Loja", () => {
  it("sends every product to its external marketplace placeholder in a new tab", () => {
    render(<LojaPage />);

    for (const product of PRODUCTS) {
      const preposition = product.marketplace === "Amazon" || product.marketplace === "Shopee" ? "na" : "no";
      const link = screen.getByRole("link", {
        name: `Ver ${product.name} ${preposition} ${product.marketplace} (abre em nova aba)`,
      });

      expect(link).toHaveAttribute("href", `https://exemplo.com/${product.slug}`);
      expect(link).toHaveAttribute("target", "_blank");
    }
  });

  it("marks only affiliate recommendations as sponsored links", () => {
    render(<LojaPage />);

    for (const product of PRODUCTS) {
      const preposition = product.marketplace === "Amazon" || product.marketplace === "Shopee" ? "na" : "no";
      const link = screen.getByRole("link", {
        name: `Ver ${product.name} ${preposition} ${product.marketplace} (abre em nova aba)`,
      });

      if (product.kind === "affiliate") {
        expect(link).toHaveAttribute("rel", expect.stringContaining("sponsored"));
      } else {
        expect(link.getAttribute("rel")).not.toContain("sponsored");
      }
    }
  });
});
