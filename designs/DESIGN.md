---
name: Resonance
colors:
  surface: '#131315'
  surface-dim: '#131315'
  surface-bright: '#39393b'
  surface-container-lowest: '#0e0e10'
  surface-container-low: '#1b1b1d'
  surface-container: '#1f1f21'
  surface-container-high: '#2a2a2c'
  surface-container-highest: '#353437'
  on-surface: '#e5e1e4'
  on-surface-variant: '#c4c6d0'
  inverse-surface: '#e5e1e4'
  inverse-on-surface: '#303032'
  outline: '#8e909a'
  outline-variant: '#44474f'
  surface-tint: '#b2c5ff'
  primary: '#dae1ff'
  on-primary: '#002c72'
  primary-container: '#b1c5ff'
  on-primary-container: '#1a4dac'
  inverse-primary: '#2c59b9'
  secondary: '#c8c6c9'
  on-secondary: '#303033'
  secondary-container: '#474649'
  on-secondary-container: '#b6b4b7'
  tertiary: '#e3e1e3'
  on-tertiary: '#303032'
  tertiary-container: '#c7c5c7'
  on-tertiary-container: '#525253'
  error: '#ffb4ab'
  on-error: '#690005'
  error-container: '#93000a'
  on-error-container: '#ffdad6'
  primary-fixed: '#dae2ff'
  primary-fixed-dim: '#b2c5ff'
  on-primary-fixed: '#001847'
  on-primary-fixed-variant: '#0040a0'
  secondary-fixed: '#e4e2e5'
  secondary-fixed-dim: '#c8c6c9'
  on-secondary-fixed: '#1b1b1e'
  on-secondary-fixed-variant: '#474649'
  tertiary-fixed: '#e4e2e4'
  tertiary-fixed-dim: '#c8c6c8'
  on-tertiary-fixed: '#1b1b1d'
  on-tertiary-fixed-variant: '#474648'
  background: '#131315'
  on-background: '#e5e1e4'
  surface-variant: '#353437'
typography:
  ui-header:
    fontFamily: Hanken Grotesk
    fontSize: 11px
    fontWeight: '700'
    lineHeight: 14px
    letterSpacing: 0.04em
  display-mono:
    fontFamily: JetBrains Mono
    fontSize: 12px
    fontWeight: '500'
    lineHeight: 16px
    letterSpacing: -0.01em
  small-caps:
    fontFamily: Hanken Grotesk
    fontSize: 10px
    fontWeight: '600'
    lineHeight: 12px
    letterSpacing: 0.05em
  data-table:
    fontFamily: JetBrains Mono
    fontSize: 11px
    fontWeight: '400'
    lineHeight: 14px
  ui-label:
    fontFamily: Hanken Grotesk
    fontSize: 12px
    fontWeight: '400'
    lineHeight: 16px
  tag-label:
    fontFamily: Hanken Grotesk
    fontSize: 9px
    fontWeight: '600'
    letterSpacing: 0.05em
rounded:
  sm: 0.125rem
  DEFAULT: 0.25rem
  md: 0.375rem
  lg: 0.5rem
  xl: 0.75rem
  full: 9999px
spacing:
  sidebar_width: 16%
  main_list_width: 55%
  inspector_width: 29%
  panel_gap: 1px
  cell_padding_x: 8px
  cell_padding_y: 4px
  row_height: 28px
  header_height: 40px
  footer_height: 48px
---

## Brand & Style

Resonance is a high-precision audio asset management system designed for sound designers, engineers, and technical artists. The brand personality is **Technical, Precise, and Instrumental**. It functions as a professional tool rather than a consumer application, evoking the feeling of high-end studio hardware or a sophisticated Digital Audio Workstation (DAW).

The design style is **Modern Brutalist Utility**. It prioritizes information density and structural clarity over whitespace. Key characteristics include:
- **Monolithic Layouts:** A compact, multi-pane interface using 1px dividers to separate functional zones.
- **Micro-interactions:** Subtle hover states and high-contrast selection indicators.
- **Instrumental Aesthetic:** Dark-mode primary focus with "lit" status indicators (LED-like dots) and data-heavy tables.
- **Precision Typography:** A mix of clean sans-serif for UI navigation and monospaced fonts for technical data values.

## Colors

The palette is rooted in a **Deep Charcoal Base** (`#131315`) to reduce eye strain during long production sessions. 

- **Primary Accents:** A saturated "Electric Cobalt" (`#567fe1`) is used exclusively for active states, primary selections, and key playback indicators. This provides high visibility and a modern technical feel against the dark interface.
- **Semantic Tagging:** A specific set of muted, low-saturation pastels are used for categorical identification (e.g., Green for Nature, Yellow for Foley, Red for Impact).
- **Functional Grays:** Multiple tiers of dark grays are used to create structural hierarchy without relying on shadows. Borders use a medium-contrast "Steel" color (`#424754`) to define the tight grid.

## Typography

Typography is used as a structural tool. We employ a dual-font system:
1. **Hanken Grotesk:** Used for UI labels, headers, and general navigation. It provides a modern, clean, and legible face for standard interaction.
2. **JetBrains Mono:** Used for all "Output" and "Data" values, including filenames, timecodes, sample rates, and metadata. This reinforces the technical nature of the application and ensures tabular data remains perfectly aligned.

**Hierarchy Rules:**
- Use **Small Caps** for section headers and table column titles to denote permanent structural elements.
- Use **Mono** for any value that might change or is part of a searchable data set.
- Maintain small font sizes (9px-12px) to maximize information density on professional displays.

## Layout & Spacing

The layout follows a **Fixed-Ratio Multi-Pane Model**. The interface is split into four primary zones:
- **Top Bar:** Global navigation and search (40px).
- **Sidebar:** Navigation and filtering (16% width).
- **Main View:** Tabular data and results (55% width).
- **Inspector:** Detailed metadata and waveform preview (29% width).

**Spacing Principles:**
- **The 1px Rule:** Borders of 1px serve as the primary separators between panels.
- **Density:** We use a compact 4px/8px grid. Data rows are strictly 28px in height to allow for maximum visibility of assets.
- **Responsive Behavior:** On smaller screens (Tablets), the Inspector panel should collapse into a modal or bottom drawer. On Mobile, the sidebar becomes a hamburger menu and the data table switches to a simplified card list.

## Elevation & Depth

Resonance avoids traditional box shadows in favor of **Tonal Z-Indexing** and **Structural Outlines**.

- **Level 0 (Background):** The darkest surfaces (`#131315`) are used for the main workspace background.
- **Level 1 (Panels):** Sidebars and inspector panes use a slightly elevated tone (`#1b1b1d`).
- **Level 2 (Interaction):** Active headers and search bars use `#1f1f21`.
- **Focus/Selection:** Depth is communicated through color, not shadow. A selected row uses a 2px left border accent and a 10% primary color tint overlay. 
- **Backdrop Blur:** A subtle blur (8px) is used on the bottom player controls to give a sense of layering over the scrolling content.

## Shapes

The shape language is **Precision-Engineered Softness**. 
- **Standard UI Elements:** Buttons, input fields, and tags use a minimal 2px - 4px radius (`rounded` or `rounded-lg`).
- **Data Tags:** Use a very tight 2px radius to maintain a "stamp" or "label" look.
- **Special Elements:** Only the play button and specific status indicators use a `full` (pill) radius to distinguish them as high-priority interactive nodes.

## Components

### Buttons & Interaction
- **Primary Action:** Rounded or circular, filled with Primary color (`#567fe1`). High contrast text/icon.
- **Ghost Buttons:** No border or background; only icons/text that brighten on hover. Used for secondary utility actions.

### Data Tables
- **Rows:** 28px height. Hover state uses `surface-container-highest`. Selected state uses `primary-container/10` with a `primary` left border.
- **Headers:** Sticky, using `small-caps` typography and 1px bottom border.

### Tags & Chips
- **Status Tags:** Compact (9px text), 1px border, background at 20% opacity of the border color. Text is uppercase with wide tracking.

### Inputs
- **Search Bar:** Integrated into the header with a `surface-container-high` background and `outline-variant` border. No rounded corners except for a small 4px radius.

### Player Controls
- **Waveform View:** Low-opacity background svg with a high-contrast vertical "playhead" line and a primary-colored "progress" area.