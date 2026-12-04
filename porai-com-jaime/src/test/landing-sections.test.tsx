import { QueryClient } from "@tanstack/react-query";
import {
  RouterContextProvider,
  createMemoryHistory,
  createRouter,
} from "@tanstack/react-router";
import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { routeTree } from "@/routeTree.gen";
import { Index } from "@/routes/index";
import { Shop } from "@/components/landing/Shop";

// The landing page links to /blog, so the sections need a router around them.
// The root route renders the whole html shell, so only the router context is
// provided here and the page itself is rendered directly.
const renderPage = () => {
  const router = createRouter({
    routeTree,
    history: createMemoryHistory({ initialEntries: ["/"] }),
    context: { queryClient: new QueryClient() },
  });

  return render(
    <RouterContextProvider router={router}>
      <Index />
    </RouterContextProvider>,
  );
};

// The page gives travel tips, so the shop section must stay hidden until the
// 3D-printed items are really for sale (SHOW.shop in src/lib/site.ts).
describe("Landing sections", () => {
  it("does not show the shop section on the page", () => {
    renderPage();

    expect(screen.getByText("Perguntas frequentes")).toBeInTheDocument();
    expect(screen.queryByText("Lembranças de viagem.")).not.toBeInTheDocument();
    expect(screen.queryByText("Quanto custa")).not.toBeInTheDocument();
  });

  it("still shows the FAQ on the page", () => {
    renderPage();

    expect(screen.getByText("Perguntas frequentes")).toBeInTheDocument();
  });

  it("renders the shop section when it is turned on", () => {
    render(<Shop />);

    expect(screen.getByText("Lembranças de viagem.")).toBeInTheDocument();
    expect(screen.getByText("Luminária de ponto turístico")).toBeInTheDocument();
  });
});
