// @vitest-environment jsdom
import { render, screen, fireEvent } from "@testing-library/react";
import { test, expect, vi } from "vitest";
import { Login } from "./Login";
test("invalid forms cannot submit and password visibility is controllable", async () => {
	const done = vi.fn();
	render(<Login done={done} />);
	fireEvent.click(screen.getByRole("button", { name: "Sign in" }));
	expect(await screen.findAllByRole("alert")).toHaveLength(3);
	expect(done).not.toHaveBeenCalled();
	fireEvent.click(screen.getByLabelText("Show password"));
	expect(screen.getByLabelText("Password").getAttribute("type")).toBe("text");
});
