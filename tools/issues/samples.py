"""Test support: an item's description, as the issue form writes it."""


def work_item_description_markdown(problem="Doors stick.", criteria="- AC1: a door opens.\n- AC2: a door shuts.",
                                   out_of_scope="Keys.", open_questions="None"):
    return (f"### Problem\n\n{problem}\n\n### Acceptance criteria\n\n{criteria}\n\n"
            f"### Out of scope\n\n{out_of_scope}\n\n### Open questions\n\n{open_questions}\n")
