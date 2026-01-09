# Extended Implants Mod

This mod adds three new implants to Stardeus:

1. **Splitter Implant** - Allows installing up to 10 additional standard implants
2. **Happiness Chip** - Adds +30 mood, reduces mental activity by 10%
3. **Bionic Energy Shield** - Adds +50% protection from any damage

## Implementation Notes

### Splitter Implant UI Integration
The Splitter Implant provides UI access through the standard component UI system. To fully integrate a button directly in the body parts menu row (as specified in the PRD), additional work may be required:
- Harmony patching of the body parts UI code
- Or using game APIs if available for extending body part menu rows

Currently, the Splitter Implant UI can be accessed through:
- The body part's context menu
- The component's UI block (if visible in the management panel)

### Implant Functionality in Splitter Slots
For implants installed in Splitter slots to function and provide their bonuses, the game's body part system needs to recognize them. This may require:
- Additional system code to apply stat modifiers from splitter implants
- Or integration with the game's body part application system

The current implementation stores implant IDs in the splitter component. Full functionality may require additional integration with the game's body part stat modifier system.

