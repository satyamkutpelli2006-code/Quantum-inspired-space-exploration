import os
import sys
from reportlab.lib.pagesizes import A4
from reportlab.lib import colors
from reportlab.platypus import (
    SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, PageBreak, KeepTogether, HRFlowable
)
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.pdfgen import canvas

class NumberedCanvas(canvas.Canvas):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, **kwargs)
        self._saved_page_states = []

    def showPage(self):
        self._saved_page_states.append(dict(self.__dict__))
        self._startPage()

    def save(self):
        num_pages = len(self._saved_page_states)
        for state in self._saved_page_states:
            self.__dict__.update(state)
            self.draw_page_decorations(num_pages)
            super().showPage()
        super().save()

    def draw_page_decorations(self, page_count):
        self.saveState()
        self.setFont("Helvetica-Bold", 8)
        self.setFillColor(colors.HexColor("#64748b"))
        
        # Header (pages > 1)
        if self._pageNumber > 1:
            self.drawString(36, 810, "QUANTUMVERSE — Presentation & Viva Defense Guide")
            self.drawRightString(559, 810, "Unity 6 + ML + Quantum Simulation")
            self.setStrokeColor(colors.HexColor("#cbd5e1"))
            self.setLineWidth(0.5)
            self.line(36, 804, 559, 804)

        # Footer (all pages)
        self.setFont("Helvetica", 8)
        self.drawString(36, 25, "Confidential & Prepared for Project Presentation & Viva Defense")
        self.drawRightString(559, 25, f"Page {self._pageNumber} of {page_count}")
        self.setStrokeColor(colors.HexColor("#e2e8f0"))
        self.setLineWidth(0.5)
        self.line(36, 35, 559, 35)
        self.restoreState()

def create_presentation_pdf(output_path):
    doc = SimpleDocTemplate(
        output_path,
        pagesize=A4,
        leftMargin=36,
        rightMargin=36,
        topMargin=46,
        bottomMargin=46
    )

    styles = getSampleStyleSheet()

    # Custom typography styles
    title_style = ParagraphStyle(
        'DocTitle',
        parent=styles['Normal'],
        fontName='Helvetica-Bold',
        fontSize=22,
        leading=26,
        textColor=colors.HexColor('#0f172a'),
        alignment=1, # Center
        spaceAfter=4
    )

    subtitle_style = ParagraphStyle(
        'DocSubTitle',
        parent=styles['Normal'],
        fontName='Helvetica',
        fontSize=11,
        leading=15,
        textColor=colors.HexColor('#475569'),
        alignment=1, # Center
        spaceAfter=12
    )

    h1_style = ParagraphStyle(
        'Heading1_Custom',
        parent=styles['Normal'],
        fontName='Helvetica-Bold',
        fontSize=13,
        leading=17,
        textColor=colors.HexColor('#0f172a'),
        spaceBefore=12,
        spaceAfter=6,
        keepWithNext=True
    )

    h2_style = ParagraphStyle(
        'Heading2_Custom',
        parent=styles['Normal'],
        fontName='Helvetica-Bold',
        fontSize=10.5,
        leading=14,
        textColor=colors.HexColor('#0369a1'),
        spaceBefore=8,
        spaceAfter=4,
        keepWithNext=True
    )

    body_style = ParagraphStyle(
        'Body_Custom',
        parent=styles['Normal'],
        fontName='Helvetica',
        fontSize=9,
        leading=13,
        textColor=colors.HexColor('#1e293b')
    )

    body_bold = ParagraphStyle(
        'Body_Bold',
        parent=body_style,
        fontName='Helvetica-Bold'
    )

    speech_text = ParagraphStyle(
        'SpeechText',
        parent=styles['Normal'],
        fontName='Helvetica-Oblique',
        fontSize=9.5,
        leading=14,
        textColor=colors.HexColor('#0f172a')
    )

    speech_label = ParagraphStyle(
        'SpeechLabel',
        parent=styles['Normal'],
        fontName='Helvetica-Bold',
        fontSize=8.5,
        leading=11,
        textColor=colors.HexColor('#0284c7'),
        spaceAfter=3
    )

    action_label = ParagraphStyle(
        'ActionLabel',
        parent=styles['Normal'],
        fontName='Helvetica-Bold',
        fontSize=9.5,
        leading=13,
        textColor=colors.HexColor('#b45309')
    )

    hindi_tip = ParagraphStyle(
        'HindiTip',
        parent=styles['Normal'],
        fontName='Helvetica',
        fontSize=8.5,
        leading=12,
        textColor=colors.HexColor('#166534')
    )

    table_header = ParagraphStyle(
        'TableHeader',
        parent=styles['Normal'],
        fontName='Helvetica-Bold',
        fontSize=8.5,
        leading=11,
        textColor=colors.white
    )

    table_cell = ParagraphStyle(
        'TableCell',
        parent=styles['Normal'],
        fontName='Helvetica',
        fontSize=8,
        leading=11,
        textColor=colors.HexColor('#1e293b')
    )

    table_cell_bold = ParagraphStyle(
        'TableCellBold',
        parent=styles['Normal'],
        fontName='Helvetica-Bold',
        fontSize=8,
        leading=11,
        textColor=colors.HexColor('#0f172a')
    )

    qa_q = ParagraphStyle(
        'QA_Q',
        parent=styles['Normal'],
        fontName='Helvetica-Bold',
        fontSize=9.5,
        leading=13,
        textColor=colors.HexColor('#b45309'),
        spaceAfter=3
    )

    qa_a = ParagraphStyle(
        'QA_A',
        parent=styles['Normal'],
        fontName='Helvetica',
        fontSize=8.8,
        leading=12.5,
        textColor=colors.HexColor('#1e293b')
    )

    story = []

    # Title Banner Box
    title_data = [
        [Paragraph("QUANTUMVERSE — PRESENTATION & VIVA DEFENSE GUIDE", title_style)],
        [Paragraph("<b>An AI/ML & Quantum-Simulated 3D Space Exploration Experience</b><br/>Built with Unity 6 LTS (URP, C#), Scikit-Learn, PyTorch / ML-Agents", subtitle_style)],
        [Paragraph("<font color='#0284c7'><b>Core Tech:</b></font> 8-Feature Random Forest &bull; Unsupervised Isolation Forest &bull; Shannon Entropy Wavefunction Collapse &bull; 5-Level Progressive Campaign", ParagraphStyle('Sub', parent=subtitle_style, fontSize=8.5, textColor=colors.HexColor('#334155')))]
    ]
    t_title = Table(title_data, colWidths=[523])
    t_title.setStyle(TableStyle([
        ('BACKGROUND', (0,0), (-1,-1), colors.HexColor('#f8fafc')),
        ('BOX', (0,0), (-1,-1), 1.5, colors.HexColor('#0284c7')),
        ('TOPPADDING', (0,0), (-1,-1), 10),
        ('BOTTOMPADDING', (0,0), (-1,-1), 10),
        ('LEFTPADDING', (0,0), (-1,-1), 16),
        ('RIGHTPADDING', (0,0), (-1,-1), 16),
        ('ALIGN', (0,0), (-1,-1), 'CENTER')
    ]))
    story.append(t_title)
    story.append(Spacer(1, 10))

    # SECTION 1: Presentation Rules
    story.append(Paragraph("1. RULES OF PRESENTATION (Kaise Bolna Hai)", h1_style))
    rules_text = (
        "<b>1. Confidence & Posture:</b> Sir ki taraf dekh kar steady aur clear voice mein start karein.<br/>"
        "<b>2. Do Not Rush:</b> Har point ke baad 1 second ka pause lein taaki Sir content process kar sakein.<br/>"
        "<b>3. Show, Don't Just Tell:</b> Jab aap ML ya Quantum bolein, screen par scanner <b>[F]</b> aur collapse <b>[C]</b> daba kar live numbers badalte hue dikhayein.<br/>"
        "<b>4. Language Blend:</b> Starting formal English mein bolein; deep architecture aur logic Sir ke response ke hisab se Hindi/Hinglish mein explain karein."
    )
    t_rules = Table([[Paragraph(rules_text, body_style)]], colWidths=[523])
    t_rules.setStyle(TableStyle([
        ('BACKGROUND', (0,0), (-1,-1), colors.HexColor('#f1f5f9')),
        ('BOX', (0,0), (-1,-1), 0.8, colors.HexColor('#cbd5e1')),
        ('PADDING', (0,0), (-1,-1), 8)
    ]))
    story.append(t_rules)
    story.append(Spacer(1, 10))

    # SECTION 2: Opening Pitch
    story.append(Paragraph("2. PHASE 1: OPENING PITCH (Pehle 60 Seconds - Word-to-Word English)", h1_style))
    speech_1 = (
        '<font color="#0284c7"><b>🗣️ WHAT TO SPEAK IN FRONT OF SIR:</b></font><br/><br/>'
        '"Good morning Sir. Today I am presenting my project, <b>QuantumVerse</b> — an advanced 3D space exploration and survival system built using <b>Unity 6 LTS</b> on the <b>Universal Render Pipeline (URP)</b>.<br/><br/>'
        'Unlike conventional games that rely on hardcoded script events, QuantumVerse introduces an <b>intelligent planetary ecosystem</b> powered by real Machine Learning models and a Quantum Superposition engine:<br/>'
        '&bull; An <b>8-Feature Random Forest Classifier</b> predicts alien biomes from environmental sensor telemetry.<br/>'
        '&bull; An unsupervised <b>Isolation Forest Anomaly Detector</b> detects hazardous radiation and atmospheric spikes in real time.<br/>'
        '&bull; It integrates <b>Quantum Probability & Shannon Information Entropy</b>, where unobserved biomes exist in superposition and physically collapse upon player measurement.<br/>'
        '&bull; All of this is wrapped into a <b>5-Level progressive space campaign</b> featuring cinematic shuttle entry, spacesuit survival telemetry, modular weapons, and an Apex Multi-Phase Boss encounter.<br/><br/>'
        '<i>With your permission Sir, I would like to demonstrate the live gameplay, followed by the system architecture and code walkthrough.</i>"'
    )
    t_speech1 = Table([[Paragraph(speech_1, speech_text)]], colWidths=[523])
    t_speech1.setStyle(TableStyle([
        ('BACKGROUND', (0,0), (-1,-1), colors.HexColor('#f0f9ff')),
        ('LINELEFT', (0,0), (0,0), 3.5, colors.HexColor('#0284c7')),
        ('BOX', (0,0), (-1,-1), 0.5, colors.HexColor('#bae6fd')),
        ('PADDING', (0,0), (-1,-1), 10)
    ]))
    story.append(t_speech1)
    story.append(Spacer(1, 10))

    # SECTION 3: Live Demo Walkthrough
    story.append(Paragraph("3. PHASE 2: LIVE DEMO WALKTHROUGH (Step-by-Step)", h1_style))
    demo_steps = [
        ("Step 1: Spaceship Landing",
         "Press Play in Unity. Shuttle descends from sky, thrusters flare, landing gear compresses.",
         '"Sir, notice the expedition shuttle performing an atmospheric descent with custom ease-out trajectory interpolation, dynamic URP thruster lights, and hydraulic compression. The astronaut disembarks facing outward into the valley."'),
        ("Step 2: Sci-Fi Glassmorphic HUD",
         "Walk with WASD and point to screen corners.",
         '"On screen is our unified zero-clutter HUD: Top-center is the 5-Level sequential campaign ribbon. Top-left tracks the active directive. Bottom-left shows EVA vitals (Health, Oxygen, Food, Energy) with automatic Safe Zone re-oxygenation. Bottom-right tracks munitions."'),
        ("Step 3: Level 1 - Sustenance Collection",
         "Walk to 3 Alien Fruits and collect them.",
         '"In Level 1, the player collects planetary sustenance. Notice how the trigger colliders register the pickup and smoothly update our objective progress ribbon at the top."'),
        ("Step 4: Real AI/ML Scanner ([F] Key)",
         "Press [F] key. Holographic panel expands in top-right.",
         '"When I press [F], our onboard sensors sweep the terrain across 8 dimensions. Here, our Random Forest Classifier calculates biome class probabilities, while our Isolation Forest computes an anomaly score against calibrated baseline thresholds."'),
        ("Step 5: Quantum Superposition & Collapse ([C] Key)",
         "Point to Shannon Entropy reading, then press [C].",
         '"Notice the Shannon Information Entropy in bits. Prior to observation, the biome is in a 4-state superposition. When I press [C], the observer interaction collapses the wavefunction, locking the eigenstate into reality and dropping entropy to zero."'),
        ("Step 6: Tactical Weapon Switch (Keys 1 to 5)",
         "Press keys 1, 2, 3, 4, 5 and fire.",
         '"The astronaut can switch between 5 functional weapons: Standard Energy Gun, Rapid Plasma Rifle, Cryo Blaster, Railgun, and Quantum Cannon — each with distinct projectile physics and reload timers."'),
        ("Step 7: 5-Level Progression & Boss Encounter",
         "Return to landing pad to show auto-advance banner.",
         '"The game progresses automatically across 5 levels: Exploration, Crystal Defense, Cryogenic Recon, Hazardous Alien Ruins (guarded by a 110 HP Ravager), culminating in Level 5: Final Boss Battle against the Dread Leviathan (600 HP) featuring a 3-Phase FSM."')
    ]

    for title, action, speech in demo_steps:
        step_content = (
            f"<b><font color='#b45309'>{title}</font></b><br/>"
            f"<b>• Screen Action:</b> {action}<br/>"
            f"<b>• What to Speak:</b> <i>{speech}</i>"
        )
        t_step = Table([[Paragraph(step_content, body_style)]], colWidths=[523])
        t_step.setStyle(TableStyle([
            ('BACKGROUND', (0,0), (-1,-1), colors.HexColor('#fffbeb')),
            ('LINELEFT', (0,0), (0,0), 3, colors.HexColor('#d97706')),
            ('BOX', (0,0), (-1,-1), 0.5, colors.HexColor('#fde68a')),
            ('PADDING', (0,0), (-1,-1), 6)
        ]))
        story.append(t_step)
        story.append(Spacer(1, 4))

    story.append(Spacer(1, 6))

    # SECTION 4: 4 Technical Pillars
    story.append(Paragraph("4. PHASE 3: THE 4 TECHNICAL PILLARS (System Architecture)", h1_style))
    pillars_data = [
        [Paragraph("Pillar", table_header), Paragraph("Technology", table_header), Paragraph("Technical Implementation", table_header)],
        [Paragraph("<b>1. Engine & Visuals</b>", table_cell_bold),
         Paragraph("Unity 6 LTS + URP", table_cell),
         Paragraph("Custom runtime URP Lit shaders (_BaseColor, _Metallic, realtime emission), dynamic volumetric fog, ease-out cinematic landing camera interpolation.", table_cell)],
        [Paragraph("<b>2. Machine Learning</b>", table_cell_bold),
         Paragraph("Scikit-Learn & C# Traversals", table_cell),
         Paragraph("8-Feature Random Forest (20 trees) + Unsupervised Isolation Forest (15 trees) ported directly to C# for zero-latency 60 FPS in-game inference.", table_cell)],
        [Paragraph("<b>3. Quantum Simulator</b>", table_cell_bold),
         Paragraph("Probability & Entropy", table_cell),
         Paragraph("Multivariate superposition vector |Ψ⟩, real-time Shannon Entropy H(X) = -Σ p log2(p), and Bayesian wavefunction collapse upon observation.", table_cell)],
        [Paragraph("<b>4. Campaign & AI</b>", table_cell_bold),
         Paragraph("Finite State Machines", table_cell),
         Paragraph("5 sequential levels, 110 HP Ravager guardian, and 600 HP Dread Leviathan with 3-phase AI (Ranged, Minion Summoning, Enraged Frenzy mode).", table_cell)]
    ]
    t_pillars = Table(pillars_data, colWidths=[105, 115, 303])
    t_pillars.setStyle(TableStyle([
        ('BACKGROUND', (0,0), (-1,0), colors.HexColor('#0f172a')),
        ('BOX', (0,0), (-1,-1), 1, colors.HexColor('#cbd5e1')),
        ('INNERGRID', (0,0), (-1,-1), 0.5, colors.HexColor('#e2e8f0')),
        ('TOPPADDING', (0,0), (-1,-1), 5),
        ('BOTTOMPADDING', (0,0), (-1,-1), 5),
        ('LEFTPADDING', (0,0), (-1,-1), 6),
        ('RIGHTPADDING', (0,0), (-1,-1), 6),
        ('ROWBACKGROUNDS', (0,1), (-1,-1), [colors.white, colors.HexColor('#f8fafc')])
    ]))
    story.append(t_pillars)
    story.append(Spacer(1, 10))

    # SECTION 5: Top 10 Viva Questions & Answers
    story.append(Paragraph("5. PHASE 4: TOP 10 EXPECTED VIVA QUESTIONS & ANSWERS", h1_style))
    viva_qa = [
        ("Q1: Is the Machine Learning real, or just hardcoded if-else statements?",
         '<b>Answer:</b> "Sir, it is 100% authentic Machine Learning. In our <code>ml_core/</code> folder, we trained Random Forest and Isolation Forest models in Python using Scikit-Learn on multi-dimensional planetary sensor data. We then exported the decision tree graph topologies, splitting features, thresholds, and node weights into serializable C# classes (<code>RandomForestBiomeClassifier.cs</code> and <code>IsolationForestAnomalyDetector.cs</code>). During runtime, Unity executes actual decision-tree traversals with zero frame lag."'),
        
        ("Q2: What is Isolation Forest and why did you choose it over others?",
         '<b>Answer:</b> "Sir, Isolation Forest is an unsupervised algorithm specifically designed for anomaly detection. Anomalies are \'few and different\', so they isolate closer to the root of a tree. It calculates the average path length E(h(x)) to produce an anomaly score s ∈ [0, 1]. We used it because in deep space exploration, you cannot pre-label unknown alien hazards."'),
        
        ("Q3: What is Shannon Entropy and why is it calculated in your game?",
         '<b>Answer:</b> "Sir, Shannon Entropy H(X) = -Σ p log2(p) measures information uncertainty. When 4 biomes are in equal superposition, entropy is maximum (2.000 bits). As the player sweeps the planet, observation evidence updates the probabilities, reducing entropy until wavefunction collapse locks it to 0.000 bits."'),
        
        ("Q4: How does the Spaceship Landing Sequence work technically?",
         '<b>Answer:</b> "Sir, it is implemented in <code>OrbitalShuttleLauncher.cs</code>. It uses a state-driven cinematic sequencer. During descent, player input is locked and camera follows a glide spline. The shuttle interpolates with smooth step easing. Upon touchdown, thrusters settle, landing gear compresses, and the astronaut spawns 8.2m forward facing outward."'),
        
        ("Q5: How did you solve UI clutter and overlapping text?",
         '<b>Answer:</b> "Sir, we created a single master HUD in <code>QuantumVerseMasterHUD.cs</code> and implemented <code>DisableLegacyCanvasHUDs()</code> to shut down old conflicting canvases. Furthermore, the AI sensor suite stays collapsed as a sleek 36px status pill and only expands when [F] or [T] is pressed."'),
        
        ("Q6: How does the Survival system work?",
         '<b>Answer:</b> "Sir, the survival engine in <code>PlayerSurvival.cs</code> executes continuous differential math per frame: Oxygen depletes at -4%/sec outside; entering the Landing Zone safe radius refills oxygen at +18%/sec; caloric food drains steadily; and if oxygen reaches 0%, health decays at -7%/sec."'),
        
        ("Q7: How is the Boss AI implemented?",
         '<b>Answer:</b> "Sir, the Dread Leviathan has 600 HP and a 3-Phase FSM in <code>AlienBoss.cs</code>. Phase 1 (100%-66% HP) does ranged energy bombardments. Phase 2 (66%-33% HP) spawns minion swarms and shockwave dashes. Phase 3 (&lt;33% HP) enters an Enraged Frenzy state with halved cooldowns and red kinetic particle aura."'),
        
        ("Q8: How do the weapons work? Raycast or Projectile?",
         '<b>Answer:</b> "Sir, we implemented a hybrid ballistic system in <code>PlayerWeapon.cs</code>. Fast energy weapons like the Plasma Rifle and Railgun use high-frequency raycasting with visual trail renderers for instant hit registration. Heavy weapons and Grenades use physics-based kinematic projectiles with gravitational arcs and spherical blast damage."'),
        
        ("Q9: What Unity packages or assets were used?",
         '<b>Answer:</b> "Sir, the core system relies entirely on native Unity 6 LTS architecture: Universal Render Pipeline (URP), Unity Input System, and standard C# .NET libraries. All ML inference trees, quantum entropy calculators, and FSM behaviors were authored from scratch to ensure full transparency and lightweight performance."'),
        
        ("Q10: What was the biggest technical challenge and your solution?",
         '<b>Answer:</b> "Sir, the biggest challenge was achieving real-time ML inference and mathematical quantum simulation directly inside a 60 FPS Unity gameplay loop without causing frame stutters. We solved this by avoiding external HTTP/Python IPC calls during gameplay, porting the mathematical inference trees directly into C#, and caching all UI textures."')
    ]

    for q, a in viva_qa:
        qa_content = f"<font color='#b45309'><b>{q}</b></font><br/>{a}"
        t_qa = Table([[Paragraph(qa_content, body_style)]], colWidths=[523])
        t_qa.setStyle(TableStyle([
            ('BACKGROUND', (0,0), (-1,-1), colors.HexColor('#f8fafc')),
            ('BOX', (0,0), (-1,-1), 0.5, colors.HexColor('#cbd5e1')),
            ('PADDING', (0,0), (-1,-1), 6)
        ]))
        story.append(t_qa)
        story.append(Spacer(1, 4))

    story.append(Spacer(1, 6))

    # SECTION 6: Code Cheat-Sheet
    story.append(Paragraph("6. PHASE 5: CODE CHEAT-SHEET (Sir Kahe 'Code Dikhao')", h1_style))
    code_data = [
        [Paragraph("System", table_header), Paragraph("File Path to Open", table_header), Paragraph("Specific Method / Logic to Show", table_header)],
        [Paragraph("Random Forest ML", table_cell_bold), Paragraph("Assets/QuantumVerse/Scripts/ML/RandomForestBiomeClassifier.cs", table_cell), Paragraph("<code>PredictBiome()</code> &amp; tree traversal loop", table_cell)],
        [Paragraph("Isolation Forest ML", table_cell_bold), Paragraph("Assets/QuantumVerse/Scripts/ML/IsolationForestAnomalyDetector.cs", table_cell), Paragraph("<code>DetectAnomaly()</code> &amp; <code>PathLength()</code>", table_cell)],
        [Paragraph("Quantum Entropy", table_cell_bold), Paragraph("Assets/QuantumVerse/Scripts/Quantum/QuantumProbabilityState.cs", table_cell), Paragraph("<code>CalculateEntropy()</code> (-p*log2(p)) &amp; <code>CollapseState()</code>", table_cell)],
        [Paragraph("Spaceship Landing", table_cell_bold), Paragraph("Assets/QuantumVerse/Exploration/OrbitalShuttleLauncher.cs", table_cell), Paragraph("<code>PlaySpaceshipLandingIntroSequence()</code> &amp; touchdown", table_cell)],
        [Paragraph("Master UI / HUD", table_cell_bold), Paragraph("Assets/QuantumVerse/Scripts/UI/QuantumVerseMasterHUD.cs", table_cell), Paragraph("<code>DrawTopLevelProgressionBar()</code> &amp; <code>DrawSurvivalHUD()</code>", table_cell)],
        [Paragraph("5-Level Campaign", table_cell_bold), Paragraph("Assets/QuantumVerse/Scripts/Gameplay/LevelManager.cs", table_cell), Paragraph("<code>AdvanceToLevel()</code> &amp; sequential unlocking", table_cell)],
        [Paragraph("Boss 3-Phase AI", table_cell_bold), Paragraph("Assets/QuantumVerse/Scripts/Gameplay/AlienBoss.cs", table_cell), Paragraph("Health threshold transitions (66% and 33% HP) in <code>Update()</code>", table_cell)]
    ]
    t_code = Table(code_data, colWidths=[110, 203, 210])
    t_code.setStyle(TableStyle([
        ('BACKGROUND', (0,0), (-1,0), colors.HexColor('#0f172a')),
        ('BOX', (0,0), (-1,-1), 1, colors.HexColor('#cbd5e1')),
        ('INNERGRID', (0,0), (-1,-1), 0.5, colors.HexColor('#e2e8f0')),
        ('TOPPADDING', (0,0), (-1,-1), 4),
        ('BOTTOMPADDING', (0,0), (-1,-1), 4),
        ('LEFTPADDING', (0,0), (-1,-1), 6),
        ('RIGHTPADDING', (0,0), (-1,-1), 6),
        ('ROWBACKGROUNDS', (0,1), (-1,-1), [colors.white, colors.HexColor('#f8fafc')])
    ]))
    story.append(t_code)
    story.append(Spacer(1, 10))

    # SECTION 7: Closing Speech
    story.append(Paragraph("7. PHASE 6: CLOSING STATEMENT (Ending Speech)", h1_style))
    speech_end = (
        '<font color="#0284c7"><b>🗣️ CONCLUDING SPEECH TO SIR:</b></font><br/><br/>'
        '"To conclude Sir, <b>QuantumVerse</b> bridges the gap between scientific machine learning models, quantum probability concepts, and interactive 3D game engineering. It demonstrates that advanced algorithms can directly enhance gameplay depth, procedural variety, and player immersion rather than being just theoretical concepts.<br/><br/>'
        '<i>Thank you very much for your time Sir. I am ready to answer any questions or walk through specific parts of the codebase.</i>"'
    )
    t_end = Table([[Paragraph(speech_end, speech_text)]], colWidths=[523])
    t_end.setStyle(TableStyle([
        ('BACKGROUND', (0,0), (-1,-1), colors.HexColor('#f0fdf4')),
        ('LINELEFT', (0,0), (0,0), 3.5, colors.HexColor('#16a34a')),
        ('BOX', (0,0), (-1,-1), 0.5, colors.HexColor('#bbf7d0')),
        ('PADDING', (0,0), (-1,-1), 10)
    ]))
    story.append(t_end)

    # Build Document
    doc.build(story, canvasmaker=NumberedCanvas)
    print(f"PDF Successfully generated at: {output_path}")

if __name__ == '__main__':
    target = r"c:\Users\tusha\OneDrive\Desktop\space exploration\QUANTUMVERSE_PRESENTATION_SCRIPT.pdf"
    if len(sys.argv) > 1:
        target = sys.argv[1]
    create_presentation_pdf(target)

