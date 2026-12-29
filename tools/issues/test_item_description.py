import unittest

from item_description import (acceptance_criterion_numbers, has_no_open_questions, missing_or_blank_required_sections,
                              section_text_by_heading)
from samples import work_item_description_markdown


class WorkItemSectionAndCriteriaTests(unittest.TestCase):
    # Breaks if a complete item is rejected at `ready`.
    def test_a_filled_description_lacks_no_section(self):
        self.assertEqual(missing_or_blank_required_sections(work_item_description_markdown()), [])

    # Breaks if an empty form field passes as filled.
    def test_a_section_left_empty_by_the_form_is_missing(self):
        description = work_item_description_markdown(out_of_scope="_No response_")
        self.assertEqual(missing_or_blank_required_sections(description), ["Out of scope"])

    # Breaks if a template's hint comment counts as content.
    def test_a_section_holding_only_a_comment_is_missing(self):
        description = work_item_description_markdown(problem="<!-- what is wrong -->")
        self.assertEqual(missing_or_blank_required_sections(description), ["Problem"])

    # Breaks if rough notes pass as refined.
    def test_rough_notes_lack_every_section(self):
        self.assertEqual(len(missing_or_blank_required_sections("doors are sticky")), 4)

    # Breaks if a sub-heading cuts its section short.
    def test_a_deeper_heading_stays_in_its_section(self):
        sections = section_text_by_heading("## Problem\n\n### Detail\ntext")
        self.assertIn("text", sections["problem"])

    # Breaks if a shell comment in an example is read as a heading.
    def test_a_line_in_a_code_fence_is_not_a_heading(self):
        sections = section_text_by_heading("## Problem\n```\n# make\n```")
        self.assertEqual(list(sections), ["problem"])

    # Breaks if one of two sections of the same name is silently dropped.
    def test_a_section_written_twice_is_named_in_the_error(self):
        with self.assertRaisesRegex(ValueError, "'Problem'"):
            section_text_by_heading("## Problem\na\n## Problem\nb")

    # Breaks if the PR check asks for the wrong criteria, for example one that is only referred to.
    def test_criteria_are_the_numbers_that_start_a_line(self):
        criteria = "- [ ] AC1: a, unlike AC9\n**AC2** b\n3. AC3: c"
        description = work_item_description_markdown(criteria=criteria)
        self.assertEqual(acceptance_criterion_numbers(description), [1, 2, 3])

    # Breaks if two criteria with one number are checked as one.
    def test_a_repeated_criterion_number_is_named_in_the_error(self):
        with self.assertRaisesRegex(ValueError, "AC1"):
            acceptance_criterion_numbers(work_item_description_markdown(criteria="AC1: a\nAC1: b"))

    # Breaks if a refined item with nothing to ask is never marked ready.
    def test_none_with_a_full_stop_means_no_open_questions(self):
        self.assertTrue(has_no_open_questions(work_item_description_markdown(open_questions="- None.")))

    # Breaks if an item with a question is marked ready.
    def test_a_question_is_an_open_question(self):
        description = work_item_description_markdown(open_questions="None of the doors? Which one?")
        self.assertFalse(has_no_open_questions(description))


if __name__ == "__main__":
    unittest.main()
