// @vitest-environment jsdom
import { render, screen } from "@testing-library/react";
import { test, expect } from "vitest";
import { Preview } from "./preview";
test("public preview cannot collect credentials", () => {
	const { container } = render(<Preview />);
	expect(screen.getByText(/Sign-in is disabled/)).toBeTruthy();
	expect(container.querySelector("form")).toBeNull();
	expect(container.querySelectorAll("input:disabled")).toHaveLength(3);
	expect(container.querySelector("input:enabled,button:enabled")).toBeNull();
});
