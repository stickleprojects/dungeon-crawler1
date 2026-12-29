"""Reads a work item's description: the four sections of docs/ways-of-working.md section 1."""
import re

# The issue form (.github/ISSUE_TEMPLATE/item.yml) writes these headings; renaming one breaks every open item.
ACCEPTANCE_CRITERIA, OPEN_QUESTIONS = "Acceptance criteria", "Open questions"
REQUIRED_WORK_ITEM_HEADINGS = ("Problem", ACCEPTANCE_CRITERIA, "Out of scope", OPEN_QUESTIONS)


def section_text_by_heading(description):
    """The text under each heading, keyed by the heading in lower case. Deeper headings stay in their section."""
    sections, heading, level, fenced = {}, None, 0, False
    for line in re.sub(r"<!--.*?-->", "", description, flags=re.DOTALL).splitlines():
        if line.lstrip().startswith("```"):
            fenced = not fenced
        found = None if fenced else re.match(r"(#{1,6})\s+(.*?)\s*#*\s*$", line)
        if found and (heading is None or len(found[1]) <= level):
            heading, level = found[2].casefold(), len(found[1])
            if heading in sections and heading in (name.casefold() for name in REQUIRED_WORK_ITEM_HEADINGS):
                raise ValueError(f"the description has the heading '{found[2]}' twice")
            sections[heading] = ""
        elif heading is not None:
            sections[heading] += line + "\n"
    return {name: text.strip() for name, text in sections.items()}


def missing_or_blank_required_sections(description):
    sections = section_text_by_heading(description)
    # "_No response_" is what an issue form writes for a field left empty.
    return [name for name in REQUIRED_WORK_ITEM_HEADINGS if sections.get(name.casefold(), "") in ("", "_No response_")]


def has_no_open_questions(description):
    answer = section_text_by_heading(description).get(OPEN_QUESTIONS.casefold(), "")
    return answer.lstrip("-* ").rstrip(". ").casefold() == "none"


def acceptance_criterion_numbers(description):
    """The n of each "ACn" that starts a line (or list entry) of the acceptance criteria."""
    criteria = section_text_by_heading(description).get(ACCEPTANCE_CRITERIA.casefold(), "")
    marker = r"^\s*(?:(?:[-*+]|\d+\.)\s+(?:\[[ xX]\]\s*)?)?\**AC(\d+)\b"
    numbers = [int(number) for number in re.findall(marker, criteria, flags=re.MULTILINE)]
    repeated = sorted({number for number in numbers if numbers.count(number) > 1})
    if repeated:
        raise ValueError(f"the acceptance criteria number AC{repeated[0]} is used twice")
    return numbers
